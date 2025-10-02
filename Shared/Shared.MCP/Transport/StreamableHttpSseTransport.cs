using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.MCP.Configuration;
using Shared.MCP.Interfaces;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;

namespace Shared.MCP.Transport;

/// <summary>
/// Streamable HTTP Server-Sent Events transport for MCP communication
/// Supports MCP inspector connections without requiring a full web application
/// </summary>
public class StreamableHttpSseTransport : IMcpTransport, IHostedService
{
    private readonly ILogger<StreamableHttpSseTransport> _logger;
    private readonly McpServerOptions _options;
    private readonly Channel<string> _messageChannel;
    private readonly ChannelWriter<string> _messageWriter;
    private readonly ChannelReader<string> _messageReader;
    private HttpListener? _httpListener;
    private CancellationTokenSource? _cancellationTokenSource;
    private Task? _listenerTask;
    private readonly Dictionary<string, SseConnection> _connections = new();
    private readonly object _connectionsLock = new();
    private TaskCompletionSource<string>? _synchronousResponseHandler;

    public StreamableHttpSseTransport(
        ILogger<StreamableHttpSseTransport> logger,
        IOptions<McpServerOptions> options)
    {
        _logger = logger;
        _options = options.Value;
        var channel = Channel.CreateUnbounded<string>();
        _messageChannel = channel;
        _messageWriter = channel.Writer;
        _messageReader = channel.Reader;
    }

    /// <summary>
    /// Event raised when a message is received
    /// </summary>
    public event Func<string, Task>? MessageReceived;

    /// <summary>
    /// Starts the transport layer
    /// </summary>
    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting Streamable HTTP SSE transport on {Host}:{Port}",
            _options.Http.Host, _options.Http.Port);

        _cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        try
        {
            _httpListener = new HttpListener();
            var basePath = string.IsNullOrEmpty(_options.Http.BasePath) ? "/mcp" : _options.Http.BasePath;
            var baseUrl = $"http://127.0.0.1:{_options.Http.Port}{basePath}/";
            _httpListener.Prefixes.Add(baseUrl);
            _httpListener.Start();

            _logger.LogInformation("HTTP listener started on {BaseUrl}", baseUrl);
            _logger.LogInformation("SSE endpoint: {SseEndpoint}", $"{baseUrl.TrimEnd('/')}{_options.Http.SsePath}");
            _logger.LogInformation("Message endpoint: {MessageEndpoint}", $"{baseUrl.TrimEnd('/')}{_options.Http.MessagePath}");

            // Start the listener task
            _listenerTask = Task.Run(() => ListenForRequestsAsync(_cancellationTokenSource.Token),
                _cancellationTokenSource.Token);

            // Start message broadcasting task
            _ = Task.Run(() => BroadcastMessagesAsync(_cancellationTokenSource.Token),
                _cancellationTokenSource.Token);

            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start HTTP listener");
            throw;
        }
    }

    /// <summary>
    /// Stops the transport layer
    /// </summary>
    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Stopping Streamable HTTP SSE transport");

        _cancellationTokenSource?.Cancel();

        // Close all SSE connections
        lock (_connectionsLock)
        {
            foreach (var connection in _connections.Values)
            {
                connection.Close();
            }
            _connections.Clear();
        }

        // Stop HTTP listener
        _httpListener?.Stop();
        _httpListener?.Close();

        // Wait for listener task to complete
        if (_listenerTask != null)
        {
            try
            {
                await _listenerTask;
            }
            catch (OperationCanceledException)
            {
                // Expected when cancelling
            }
        }

        _cancellationTokenSource?.Dispose();
        _logger.LogInformation("Streamable HTTP SSE transport stopped");
    }

    /// <summary>
    /// Sends a message through the transport
    /// </summary>
    public async Task SendMessageAsync(string message, CancellationToken cancellationToken = default)
    {
        try
        {
            // Check if we're in synchronous response mode
            if (_synchronousResponseHandler != null)
            {
                _synchronousResponseHandler.SetResult(message);
                _logger.LogDebug("Message sent via synchronous response: {MessageLength} characters", message.Length);
                return;
            }

            await _messageWriter.WriteAsync(message, cancellationToken);
            _logger.LogDebug("Message queued for broadcasting: {MessageLength} characters", message.Length);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to queue message - channel may be closed");
            throw;
        }
    }

    private async Task ListenForRequestsAsync(CancellationToken cancellationToken)
    {
        _logger.LogDebug("Started HTTP request listener");

        try
        {
            while (!cancellationToken.IsCancellationRequested && _httpListener?.IsListening == true)
            {
                try
                {
                    var context = await _httpListener.GetContextAsync();
                    
                    // Handle request in background to avoid blocking the listener
                    _ = Task.Run(() => HandleRequestAsync(context, cancellationToken), cancellationToken);
                }
                catch (HttpListenerException ex) when (ex.ErrorCode == 995) // ERROR_OPERATION_ABORTED
                {
                    // Expected when stopping the listener
                    break;
                }
                catch (ObjectDisposedException)
                {
                    // Expected when stopping the listener
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error accepting HTTP request");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when cancelling
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in HTTP request listener");
        }

        _logger.LogDebug("HTTP request listener stopped");
    }

    private async Task HandleRequestAsync(HttpListenerContext context, CancellationToken cancellationToken)
    {
        var request = context.Request;
        var response = context.Response;

        try
        {
            _logger.LogDebug("Handling {Method} request to {Url}", request.HttpMethod, request.Url?.PathAndQuery);

            var path = request.Url?.AbsolutePath ?? "";

            // Handle CORS preflight requests
            if (request.HttpMethod == "OPTIONS")
            {
                await HandleCorsPreflightAsync(context, cancellationToken);
            }
            else if (path.EndsWith(_options.Http.SsePath))
            {
                await HandleSseConnectionAsync(context, cancellationToken);
            }
            else if (path.EndsWith(_options.Http.MessagePath) && request.HttpMethod == "POST")
            {
                await HandleMessagePostAsync(context, cancellationToken);
            }
            else if (path.TrimEnd('/') == _options.Http.BasePath.TrimEnd('/') && request.HttpMethod == "POST")
            {
                // Handle POST to base path (for MCP Inspector compatibility)
                await HandleMessagePostAsync(context, cancellationToken);
            }
            else
            {
                // Return 404 for unknown endpoints
                response.StatusCode = 404;
                response.Close();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling HTTP request");
            try
            {
                response.StatusCode = 500;
                response.Close();
            }
            catch
            {
                // Ignore errors when closing response
            }
        }
    }

    private static Task HandleCorsPreflightAsync(HttpListenerContext context, CancellationToken cancellationToken)
    {
        var response = context.Response;

        // Set CORS headers for preflight
        response.Headers.Add("Access-Control-Allow-Origin", "*");
        response.Headers.Add("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
        response.Headers.Add("Access-Control-Allow-Headers", "Content-Type, Cache-Control, Authorization, mcp-protocol-version");
        response.Headers.Add("Access-Control-Max-Age", "86400"); // 24 hours

        response.StatusCode = 200;
        response.Close();

        return Task.CompletedTask;
    }

    private async Task HandleSseConnectionAsync(HttpListenerContext context, CancellationToken cancellationToken)
    {
        var response = context.Response;
        
        // Set SSE headers
        response.ContentType = "text/event-stream";
        response.Headers.Add("Cache-Control", "no-cache");
        response.Headers.Add("Connection", "keep-alive");
        response.Headers.Add("Access-Control-Allow-Origin", "*");
        response.Headers.Add("Access-Control-Allow-Headers", "Cache-Control");

        var connectionId = Guid.NewGuid().ToString();
        var connection = new SseConnection(connectionId, response);

        lock (_connectionsLock)
        {
            _connections[connectionId] = connection;
        }

        _logger.LogInformation("SSE connection established: {ConnectionId} from {RemoteEndPoint}", 
            connectionId, context.Request.RemoteEndPoint);

        try
        {
            // Send initial endpoint event for MCP inspector compatibility
            var scheme = context.Request.IsSecureConnection ? "https" : "http";
            var host = context.Request.Headers["Host"] ?? $"{_options.Http.Host}:{_options.Http.Port}";
            var messageEndpoint = $"{scheme}://{host}{_options.Http.BasePath}{_options.Http.MessagePath}";
            
            await connection.SendEventAsync("endpoint", messageEndpoint, cancellationToken);
            _logger.LogInformation("Sent endpoint event to {ConnectionId}: {Endpoint}", connectionId, messageEndpoint);

            // Keep connection alive until cancelled or client disconnects
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("SSE connection cancelled: {ConnectionId}", connectionId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SSE connection error: {ConnectionId}", connectionId);
        }
        finally
        {
            lock (_connectionsLock)
            {
                _connections.Remove(connectionId);
            }
            connection.Close();
            _logger.LogInformation("SSE connection closed: {ConnectionId}", connectionId);
        }
    }

    private async Task HandleMessagePostAsync(HttpListenerContext context, CancellationToken cancellationToken)
    {
        var request = context.Request;
        var response = context.Response;

        try
        {
            // Read the message from the request body
            using var reader = new StreamReader(request.InputStream, Encoding.UTF8);
            var message = await reader.ReadToEndAsync();

            _logger.LogDebug("Received message via POST: {MessageLength} characters", message.Length);

            // Check if we have any SSE connections
            int connectionCount;
            lock (_connectionsLock)
            {
                connectionCount = _connections.Count;
            }

            if (connectionCount == 0)
            {
                // No SSE connections - use synchronous request-response for MCP Inspector compatibility
                _logger.LogDebug("No SSE connections detected, using synchronous response mode");

                var responseReceived = new TaskCompletionSource<string>();
                _synchronousResponseHandler = responseReceived;

                try
                {
                    // Check if this is a notification (no response expected)
                    bool isNotification = false;
                    try
                    {
                        var jsonDoc = JsonDocument.Parse(message);
                        if (jsonDoc.RootElement.TryGetProperty("method", out var methodElement))
                        {
                            var method = methodElement.GetString();
                            isNotification = method?.StartsWith("notifications/") == true;
                        }
                        else
                        {
                            // No "id" property usually means it's a notification
                            isNotification = !jsonDoc.RootElement.TryGetProperty("id", out _);
                        }
                    }
                    catch (JsonException)
                    {
                        // If we can't parse as JSON, treat as request
                        isNotification = false;
                    }

                    // Trigger the MessageReceived event
                    if (MessageReceived != null)
                    {
                        await MessageReceived(message);
                    }

                    if (isNotification)
                    {
                        // Notifications don't expect responses, return immediately
                        response.Headers.Add("Access-Control-Allow-Origin", "*");
                        response.Headers.Add("Access-Control-Allow-Headers", "Content-Type, Cache-Control, Authorization, mcp-protocol-version");
                        response.StatusCode = 200;
                        response.ContentType = "application/json";
                        var emptyResponseBytes = Encoding.UTF8.GetBytes("{}");
                        await response.OutputStream.WriteAsync(emptyResponseBytes, 0, emptyResponseBytes.Length, cancellationToken);
                    }
                    else
                    {
                        // Wait for response with timeout for requests
                        using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                        using var combinedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

                        var mcpResponse = await responseReceived.Task.WaitAsync(combinedCts.Token);

                        // Send the actual MCP response with CORS headers
                        response.Headers.Add("Access-Control-Allow-Origin", "*");
                        response.Headers.Add("Access-Control-Allow-Headers", "Content-Type, Cache-Control, Authorization, mcp-protocol-version");
                        response.StatusCode = 200;
                        response.ContentType = "application/json";
                        var responseBytes = Encoding.UTF8.GetBytes(mcpResponse ?? "{}");
                        await response.OutputStream.WriteAsync(responseBytes, 0, responseBytes.Length, cancellationToken);
                    }
                }
                catch (TaskCanceledException)
                {
                    _logger.LogWarning("Synchronous response timed out after 30 seconds");
                    response.StatusCode = 500;
                    throw;
                }
                finally
                {
                    _synchronousResponseHandler = null;
                }
            }
            else
            {
                // SSE connections exist - use asynchronous broadcast mode
                _logger.LogDebug("SSE connections detected, using asynchronous broadcast mode");

                // Trigger the MessageReceived event
                if (MessageReceived != null)
                {
                    await MessageReceived(message);
                }

                // Send OK response with CORS headers
                response.Headers.Add("Access-Control-Allow-Origin", "*");
                response.Headers.Add("Access-Control-Allow-Headers", "Content-Type, Cache-Control, Authorization, mcp-protocol-version");
                response.StatusCode = 200;
                response.ContentType = "application/json";
                var responseBytes = Encoding.UTF8.GetBytes("{}");
                await response.OutputStream.WriteAsync(responseBytes, 0, responseBytes.Length, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling message POST");
            response.StatusCode = 500;
        }
        finally
        {
            response.Close();
        }
    }

    private async Task BroadcastMessagesAsync(CancellationToken cancellationToken)
    {
        _logger.LogDebug("Started message broadcasting task");

        try
        {
            await foreach (var message in _messageReader.ReadAllAsync(cancellationToken))
            {
                _logger.LogDebug("Broadcasting message to {ConnectionCount} connections: {MessageLength} characters",
                    _connections.Count, message.Length);

                List<SseConnection> connectionsToRemove = new();
                List<SseConnection> connectionsToSend;

                // Get a snapshot of connections to avoid holding lock during async operations
                lock (_connectionsLock)
                {
                    connectionsToSend = new List<SseConnection>(_connections.Values);
                }

                // Send to all connections outside the lock
                foreach (var connection in connectionsToSend)
                {
                    try
                    {
                        await connection.SendEventAsync("message", message, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to send message to connection {ConnectionId}", connection.Id);
                        connectionsToRemove.Add(connection);
                    }
                }

                // Remove failed connections
                if (connectionsToRemove.Count > 0)
                {
                    lock (_connectionsLock)
                    {
                        foreach (var connection in connectionsToRemove)
                        {
                            _connections.Remove(connection.Id);
                            connection.Close();
                        }
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogDebug("Message broadcasting cancelled");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in message broadcasting");
        }
    }

    // IHostedService implementation
    Task IHostedService.StartAsync(CancellationToken cancellationToken) => StartAsync(cancellationToken);
    Task IHostedService.StopAsync(CancellationToken cancellationToken) => StopAsync(cancellationToken);
}

/// <summary>
/// Represents an SSE connection to a client
/// </summary>
internal class SseConnection
{
    public string Id { get; }
    private readonly HttpListenerResponse _response;
    private readonly Stream _outputStream;
    private readonly object _writeLock = new();

    public SseConnection(string id, HttpListenerResponse response)
    {
        Id = id;
        _response = response;
        _outputStream = response.OutputStream;
    }

    public Task SendEventAsync(string eventType, string data, CancellationToken cancellationToken = default)
    {
        lock (_writeLock)
        {
            try
            {
                var eventData = $"event: {eventType}\ndata: {data}\n\n";
                var bytes = Encoding.UTF8.GetBytes(eventData);
                _outputStream.Write(bytes, 0, bytes.Length);
                _outputStream.Flush();
                return Task.CompletedTask;
            }
            catch (Exception)
            {
                // Connection may be closed
                throw;
            }
        }
    }

    public void Close()
    {
        try
        {
            _outputStream?.Close();
            _response?.Close();
        }
        catch
        {
            // Ignore errors when closing
        }
    }


}
