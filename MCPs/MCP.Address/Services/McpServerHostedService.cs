using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.MCP.Configuration;
using Shared.MCP.Interfaces;
using Shared.MCP.Models;
using Shared.MCP.Transport;

namespace MCP.Address.Services;

/// <summary>
/// Hosted service that runs the MCP server with configurable transport
/// </summary>
public class McpServerHostedService : IHostedService
{
    private readonly ILogger<McpServerHostedService> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly McpServerOptions _options;
    private readonly CancellationTokenSource _cancellationTokenSource;

    public McpServerHostedService(
        ILogger<McpServerHostedService> logger,
        IServiceProvider serviceProvider,
        IOptions<McpServerOptions> options)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
        _options = options.Value;
        _cancellationTokenSource = new CancellationTokenSource();
    }

    /// <summary>
    /// Starts the MCP server
    /// </summary>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var transportType = _options.Transport?.ToUpperInvariant() ?? "STDIO";
        _logger.LogInformation("Starting MCP.Address Server with {TransportType} transport", transportType);

        try
        {
            // Wire up transport to MCP server
            var transport = _serviceProvider.GetRequiredService<IMcpTransport>();
            var mcpServer = _serviceProvider.GetRequiredService<IMcpServer>();

            // Connect transport MessageReceived event to MCP server
            transport.MessageReceived += async (message) =>
            {
                await ProcessMcpMessageAsync(message, mcpServer, transport);
            };

            // Start the transport
            await transport.StartAsync(cancellationToken);

            _logger.LogInformation("MCP.Address Server started successfully with {TransportType} transport", transportType);

            if (transportType == "STDIO")
            {
                _logger.LogInformation("Ready to receive JSON-RPC messages on stdin");
            }
            else if (transportType == "HTTP_SSE")
            {
                _logger.LogInformation("Ready to receive HTTP SSE connections on {Host}:{Port}{BasePath}",
                    _options.Http.Host, _options.Http.Port, _options.Http.BasePath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start MCP.Address Server");
            throw;
        }
    }

    /// <summary>
    /// Stops the MCP server
    /// </summary>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping MCP.Address Server");

        try
        {
            _cancellationTokenSource.Cancel();

            var transport = _serviceProvider.GetRequiredService<IMcpTransport>();
            await transport.StopAsync(cancellationToken);

            _logger.LogInformation("MCP.Address Server stopped successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error stopping MCP.Address Server");
        }
        finally
        {
            _cancellationTokenSource.Dispose();
        }
    }

    /// <summary>
    /// Processes an incoming MCP message
    /// </summary>
    private async Task ProcessMcpMessageAsync(string message, IMcpServer mcpServer, IMcpTransport transport)
    {
        try
        {
            _logger.LogDebug("Processing incoming MCP message: {MessageLength} characters", message.Length);

            // Check if this is a notification (no id field) or a request (has id field)
            using var doc = System.Text.Json.JsonDocument.Parse(message);
            var hasId = doc.RootElement.TryGetProperty("id", out _);

            if (hasId)
            {
                // This is a request - deserialize and process
                var request = System.Text.Json.JsonSerializer.Deserialize<McpRequest>(message);
                if (request != null)
                {
                    _logger.LogInformation("Processing MCP request: {Method}", request.Method);
                    var response = await mcpServer.ProcessRequestAsync(request, _cancellationTokenSource.Token);

                    // Serialize with options to ignore null values (JSON-RPC spec compliance)
                    var jsonOptions = new System.Text.Json.JsonSerializerOptions
                    {
                        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
                        PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
                    };
                    var responseJson = System.Text.Json.JsonSerializer.Serialize(response, jsonOptions);

                    _logger.LogInformation("Sending MCP response: {ResponseLength} characters", responseJson.Length);

                    // Send response back through transport
                    await transport.SendMessageAsync(responseJson, _cancellationTokenSource.Token);
                }
            }
            else
            {
                // This is a notification - deserialize and handle (no response)
                var notification = System.Text.Json.JsonSerializer.Deserialize<McpNotification>(message);
                if (notification != null)
                {
                    _logger.LogInformation("Handling MCP notification: {Method}", notification.Method);
                    await mcpServer.HandleNotificationAsync(notification, _cancellationTokenSource.Token);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing MCP message: {Message}", message);

            // Try to extract the id from the malformed request
            object? requestId = null;
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(message);
                if (doc.RootElement.TryGetProperty("id", out var idElement))
                {
                    requestId = idElement.ValueKind switch
                    {
                        System.Text.Json.JsonValueKind.Number => idElement.GetInt32(),
                        System.Text.Json.JsonValueKind.String => idElement.GetString(),
                        _ => null
                    };
                }
            }
            catch
            {
                // If we can't parse the message at all, id remains null
            }

            // Send an error response - don't use WhenWritingNull because id must always be present
            var errorResponse = new
            {
                jsonrpc = "2.0",
                id = requestId,
                error = new
                {
                    code = -32603,
                    message = ex.Message
                }
            };

            var jsonOptions = new System.Text.Json.JsonSerializerOptions
            {
                PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
            };

            var errorJson = System.Text.Json.JsonSerializer.Serialize(errorResponse, jsonOptions);

            await transport.SendMessageAsync(errorJson, _cancellationTokenSource.Token);
        }
    }
}
