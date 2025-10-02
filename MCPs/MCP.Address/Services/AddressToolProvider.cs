using Microsoft.Extensions.Logging;
using Shared.MCP.Interfaces;
using Shared.MCP.Models;
using System.Text.Json;

namespace MCP.Address.Services;

/// <summary>
/// Provides MCP tools for address management operations
/// </summary>
public class AddressToolProvider : IMcpToolProvider
{
    private readonly IAddressManagerClient _addressClient;
    private readonly ILogger<AddressToolProvider> _logger;

    public AddressToolProvider(IAddressManagerClient addressClient, ILogger<AddressToolProvider> logger)
    {
        _addressClient = addressClient;
        _logger = logger;
    }

    /// <summary>
    /// Lists all available address tools
    /// </summary>
    public Task<ListToolsResponse> ListToolsAsync(ListToolsRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Listing address tools");

        var tools = new List<McpTool>
        {
            new McpTool
            {
                Name = "get-address",
                Description = "Retrieve a specific address by ID or connection string",
                InputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        id = new { type = "string", description = "Address ID (GUID)" },
                        connection_string = new { type = "string", description = "Connection string" }
                    },
                    oneOf = new[]
                    {
                        new { required = new[] { "id" } },
                        new { required = new[] { "connection_string" } }
                    }
                }
            },
            new McpTool
            {
                Name = "list-addresses",
                Description = "List addresses with optional filtering",
                InputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        version = new { type = "string", description = "Filter by version" },
                        name = new { type = "string", description = "Filter by name" },
                        connection_string = new { type = "string", description = "Filter by connection string" },
                        limit = new { type = "integer", description = "Maximum number of results", minimum = 1, maximum = 100 }
                    }
                }
            },
            new McpTool
            {
                Name = "validate-connection-string",
                Description = "Validate a connection string format",
                InputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        connection_string = new { type = "string", description = "Connection string to validate" }
                    },
                    required = new[] { "connection_string" }
                }
            },
            new McpTool
            {
                Name = "test-connection",
                Description = "Test connectivity to an address",
                InputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        connection_string = new { type = "string", description = "Connection string to test" }
                    },
                    required = new[] { "connection_string" }
                }
            },
            new McpTool
            {
                Name = "search-addresses",
                Description = "Search addresses by various criteria",
                InputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        query = new { type = "string", description = "Search query" },
                        version = new { type = "string", description = "Filter by version" },
                        name = new { type = "string", description = "Filter by name" }
                    },
                    required = new[] { "query" }
                }
            },
            new McpTool
            {
                Name = "get-paged-addresses",
                Description = "Get paginated list of addresses with metadata",
                InputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        page = new { type = "integer", description = "Page number (1-based)", minimum = 1 },
                        page_size = new { type = "integer", description = "Page size (1-100)", minimum = 1, maximum = 100 }
                    }
                }
            },
            new McpTool
            {
                Name = "check-address-exists",
                Description = "Check if an address exists by ID",
                InputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        id = new { type = "string", description = "Address ID (GUID)" }
                    },
                    required = new[] { "id" }
                }
            },
            new McpTool
            {
                Name = "create-address",
                Description = "Create a new address entity",
                InputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        version = new { type = "string", description = "Address version" },
                        name = new { type = "string", description = "Address name" },
                        description = new { type = "string", description = "Address description (optional)" },
                        connection_string = new { type = "string", description = "Connection string" },
                        payload = new { type = "string", description = "Address payload (optional)" },
                        schema_id = new { type = "string", description = "Schema ID (GUID)" }
                    },
                    required = new[] { "version", "name", "connection_string", "schema_id" }
                }
            },
            new McpTool
            {
                Name = "update-address",
                Description = "Update an existing address",
                InputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        id = new { type = "string", description = "Address ID (GUID)" },
                        version = new { type = "string", description = "Address version" },
                        name = new { type = "string", description = "Address name" },
                        description = new { type = "string", description = "Address description (optional)" },
                        connection_string = new { type = "string", description = "Connection string" },
                        payload = new { type = "string", description = "Address payload (optional)" },
                        schema_id = new { type = "string", description = "Schema ID (GUID)" }
                    },
                    required = new[] { "id", "version", "name", "connection_string", "schema_id" }
                }
            },
            new McpTool
            {
                Name = "delete-address",
                Description = "Delete an address",
                InputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        id = new { type = "string", description = "Address ID (GUID)" }
                    },
                    required = new[] { "id" }
                }
            }
        };

        _logger.LogDebug("Listed {Count} address tools", tools.Count);

        return Task.FromResult(new ListToolsResponse
        {
            Tools = tools
        });
    }

    /// <summary>
    /// Calls a specific address tool
    /// </summary>
    public async Task<CallToolResponse> CallToolAsync(CallToolRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Calling address tool: {Name}", request.Name);

            var content = new List<McpToolContent>();

            switch (request.Name)
            {
                case "get-address":
                    content = await ExecuteGetAddressTool(request.Arguments, cancellationToken);
                    break;
                case "list-addresses":
                    content = await ExecuteListAddressesTool(request.Arguments, cancellationToken);
                    break;
                case "validate-connection-string":
                    content = await ExecuteValidateConnectionStringTool(request.Arguments, cancellationToken);
                    break;
                case "test-connection":
                    content = await ExecuteTestConnectionTool(request.Arguments, cancellationToken);
                    break;
                case "search-addresses":
                    content = await ExecuteSearchAddressesTool(request.Arguments, cancellationToken);
                    break;
                case "get-paged-addresses":
                    content = await ExecuteGetPagedAddressesTool(request.Arguments, cancellationToken);
                    break;
                case "check-address-exists":
                    content = await ExecuteCheckAddressExistsTool(request.Arguments, cancellationToken);
                    break;
                case "create-address":
                    content = await ExecuteCreateAddressTool(request.Arguments, cancellationToken);
                    break;
                case "update-address":
                    content = await ExecuteUpdateAddressTool(request.Arguments, cancellationToken);
                    break;
                case "delete-address":
                    content = await ExecuteDeleteAddressTool(request.Arguments, cancellationToken);
                    break;
                default:
                    throw new ArgumentException($"Unknown tool: {request.Name}");
            }

            return new CallToolResponse
            {
                Content = content,
                IsError = false
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling address tool: {Name}", request.Name);

            return new CallToolResponse
            {
                Content = new List<McpToolContent>
                {
                    new McpToolContent
                    {
                        Type = "text",
                        Text = $"Error: {ex.Message}"
                    }
                },
                IsError = true
            };
        }
    }

    /// <summary>
    /// Checks if a tool exists
    /// </summary>
    public Task<bool> ToolExistsAsync(string name, CancellationToken cancellationToken = default)
    {
        var validTools = new[] {
            "get-address", "list-addresses", "validate-connection-string", "test-connection", "search-addresses",
            "get-paged-addresses", "check-address-exists", "create-address", "update-address", "delete-address"
        };
        return Task.FromResult(validTools.Contains(name));
    }

    private async Task<List<McpToolContent>> ExecuteGetAddressTool(Dictionary<string, object>? arguments, CancellationToken cancellationToken)
    {
        var id = arguments?.GetValueOrDefault("id")?.ToString();
        var connectionString = arguments?.GetValueOrDefault("connection_string")?.ToString();

        AddressEntityDto? address = null;

        if (!string.IsNullOrEmpty(id) && Guid.TryParse(id, out var addressId))
        {
            address = await _addressClient.GetAddressByIdAsync(addressId, cancellationToken);
        }
        else if (!string.IsNullOrEmpty(connectionString))
        {
            address = await _addressClient.GetAddressByCompositeKeyAsync(connectionString, cancellationToken);
        }

        if (address == null)
        {
            return new List<McpToolContent>
            {
                new McpToolContent
                {
                    Type = "text",
                    Text = "Address not found"
                }
            };
        }

        return new List<McpToolContent>
        {
            new McpToolContent
            {
                Type = "text",
                Text = JsonSerializer.Serialize(address, new JsonSerializerOptions { WriteIndented = true })
            }
        };
    }

    private async Task<List<McpToolContent>> ExecuteListAddressesTool(Dictionary<string, object>? arguments, CancellationToken cancellationToken)
    {
        var version = arguments?.GetValueOrDefault("version")?.ToString();
        var name = arguments?.GetValueOrDefault("name")?.ToString();
        var connectionString = arguments?.GetValueOrDefault("connection_string")?.ToString();
        var limitStr = arguments?.GetValueOrDefault("limit")?.ToString();
        var limit = int.TryParse(limitStr, out var l) ? l : 50;

        List<AddressEntityDto> addresses;

        if (!string.IsNullOrEmpty(version))
        {
            addresses = await _addressClient.GetAddressesByVersionAsync(version, cancellationToken);
        }
        else if (!string.IsNullOrEmpty(name))
        {
            addresses = await _addressClient.GetAddressesByNameAsync(name, cancellationToken);
        }
        else if (!string.IsNullOrEmpty(connectionString))
        {
            addresses = await _addressClient.GetAddressesByConnectionStringAsync(connectionString, cancellationToken);
        }
        else
        {
            addresses = await _addressClient.GetAllAddressesAsync(cancellationToken);
        }

        // Apply limit
        addresses = addresses.Take(limit).ToList();

        return new List<McpToolContent>
        {
            new McpToolContent
            {
                Type = "text",
                Text = JsonSerializer.Serialize(addresses, new JsonSerializerOptions { WriteIndented = true })
            }
        };
    }

    private async Task<List<McpToolContent>> ExecuteValidateConnectionStringTool(Dictionary<string, object>? arguments, CancellationToken cancellationToken)
    {
        var connectionString = arguments?.GetValueOrDefault("connection_string")?.ToString();

        if (string.IsNullOrEmpty(connectionString))
        {
            throw new ArgumentException("Connection string is required");
        }

        var result = await _addressClient.ValidateConnectionStringAsync(connectionString, cancellationToken);

        return new List<McpToolContent>
        {
            new McpToolContent
            {
                Type = "text",
                Text = JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true })
            }
        };
    }

    private async Task<List<McpToolContent>> ExecuteTestConnectionTool(Dictionary<string, object>? arguments, CancellationToken cancellationToken)
    {
        var connectionString = arguments?.GetValueOrDefault("connection_string")?.ToString();

        if (string.IsNullOrEmpty(connectionString))
        {
            throw new ArgumentException("Connection string is required");
        }

        var result = await _addressClient.TestConnectionAsync(connectionString, cancellationToken);

        return new List<McpToolContent>
        {
            new McpToolContent
            {
                Type = "text",
                Text = JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true })
            }
        };
    }

    private async Task<List<McpToolContent>> ExecuteSearchAddressesTool(Dictionary<string, object>? arguments, CancellationToken cancellationToken)
    {
        var query = arguments?.GetValueOrDefault("query")?.ToString();
        var version = arguments?.GetValueOrDefault("version")?.ToString();
        var name = arguments?.GetValueOrDefault("name")?.ToString();

        if (string.IsNullOrEmpty(query))
        {
            throw new ArgumentException("Search query is required");
        }

        // Get all addresses and filter based on criteria
        var allAddresses = await _addressClient.GetAllAddressesAsync(cancellationToken);

        var filteredAddresses = allAddresses.Where(a =>
            (string.IsNullOrEmpty(version) || a.Version.Contains(query, StringComparison.OrdinalIgnoreCase)) &&
            (string.IsNullOrEmpty(name) || a.Name.Contains(name, StringComparison.OrdinalIgnoreCase)) &&
            (a.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             (a.Description?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false) ||
             a.ConnectionString.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             (a.Payload?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false))
        ).ToList();

        return new List<McpToolContent>
        {
            new McpToolContent
            {
                Type = "text",
                Text = JsonSerializer.Serialize(filteredAddresses, new JsonSerializerOptions { WriteIndented = true })
            }
        };
    }

    private async Task<List<McpToolContent>> ExecuteGetPagedAddressesTool(Dictionary<string, object>? arguments, CancellationToken cancellationToken)
    {
        var pageStr = arguments?.GetValueOrDefault("page")?.ToString();
        var pageSizeStr = arguments?.GetValueOrDefault("page_size")?.ToString();

        var page = int.TryParse(pageStr, out var p) ? p : 1;
        var pageSize = int.TryParse(pageSizeStr, out var ps) ? ps : 10;

        var result = await _addressClient.GetPagedAddressesAsync(page, pageSize, cancellationToken);

        return new List<McpToolContent>
        {
            new McpToolContent
            {
                Type = "text",
                Text = JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true })
            }
        };
    }

    private async Task<List<McpToolContent>> ExecuteCheckAddressExistsTool(Dictionary<string, object>? arguments, CancellationToken cancellationToken)
    {
        var id = arguments?.GetValueOrDefault("id")?.ToString();

        if (string.IsNullOrEmpty(id) || !Guid.TryParse(id, out var addressId))
        {
            throw new ArgumentException("Valid address ID (GUID) is required");
        }

        var exists = await _addressClient.AddressExistsAsync(addressId, cancellationToken);

        return new List<McpToolContent>
        {
            new McpToolContent
            {
                Type = "text",
                Text = JsonSerializer.Serialize(new { exists }, new JsonSerializerOptions { WriteIndented = true })
            }
        };
    }

    private async Task<List<McpToolContent>> ExecuteCreateAddressTool(Dictionary<string, object>? arguments, CancellationToken cancellationToken)
    {
        var version = arguments?.GetValueOrDefault("version")?.ToString();
        var name = arguments?.GetValueOrDefault("name")?.ToString();
        var description = arguments?.GetValueOrDefault("description")?.ToString();
        var connectionString = arguments?.GetValueOrDefault("connection_string")?.ToString();
        var payload = arguments?.GetValueOrDefault("payload")?.ToString();
        var schemaIdStr = arguments?.GetValueOrDefault("schema_id")?.ToString();

        if (string.IsNullOrEmpty(version) || string.IsNullOrEmpty(name) || string.IsNullOrEmpty(connectionString) || string.IsNullOrEmpty(schemaIdStr))
        {
            throw new ArgumentException("Version, name, connection_string, and schema_id are required");
        }

        if (!Guid.TryParse(schemaIdStr, out var schemaId))
        {
            throw new ArgumentException("Valid schema ID (GUID) is required");
        }

        var address = new AddressEntityDto
        {
            Version = version,
            Name = name,
            Description = description,
            ConnectionString = connectionString,
            Payload = payload,
            SchemaId = schemaId
        };

        var created = await _addressClient.CreateAddressAsync(address, cancellationToken);

        return new List<McpToolContent>
        {
            new McpToolContent
            {
                Type = "text",
                Text = JsonSerializer.Serialize(created, new JsonSerializerOptions { WriteIndented = true })
            }
        };
    }

    private async Task<List<McpToolContent>> ExecuteUpdateAddressTool(Dictionary<string, object>? arguments, CancellationToken cancellationToken)
    {
        var id = arguments?.GetValueOrDefault("id")?.ToString();
        var version = arguments?.GetValueOrDefault("version")?.ToString();
        var name = arguments?.GetValueOrDefault("name")?.ToString();
        var description = arguments?.GetValueOrDefault("description")?.ToString();
        var connectionString = arguments?.GetValueOrDefault("connection_string")?.ToString();
        var payload = arguments?.GetValueOrDefault("payload")?.ToString();
        var schemaIdStr = arguments?.GetValueOrDefault("schema_id")?.ToString();

        if (string.IsNullOrEmpty(id) || !Guid.TryParse(id, out var addressId))
        {
            throw new ArgumentException("Valid address ID (GUID) is required");
        }

        if (string.IsNullOrEmpty(version) || string.IsNullOrEmpty(name) || string.IsNullOrEmpty(connectionString) || string.IsNullOrEmpty(schemaIdStr))
        {
            throw new ArgumentException("Version, name, connection_string, and schema_id are required");
        }

        if (!Guid.TryParse(schemaIdStr, out var schemaId))
        {
            throw new ArgumentException("Valid schema ID (GUID) is required");
        }

        var address = new AddressEntityDto
        {
            Id = addressId,
            Version = version,
            Name = name,
            Description = description,
            ConnectionString = connectionString,
            Payload = payload,
            SchemaId = schemaId
        };

        var updated = await _addressClient.UpdateAddressAsync(addressId, address, cancellationToken);

        return new List<McpToolContent>
        {
            new McpToolContent
            {
                Type = "text",
                Text = JsonSerializer.Serialize(updated, new JsonSerializerOptions { WriteIndented = true })
            }
        };
    }

    private async Task<List<McpToolContent>> ExecuteDeleteAddressTool(Dictionary<string, object>? arguments, CancellationToken cancellationToken)
    {
        var id = arguments?.GetValueOrDefault("id")?.ToString();

        if (string.IsNullOrEmpty(id) || !Guid.TryParse(id, out var addressId))
        {
            throw new ArgumentException("Valid address ID (GUID) is required");
        }

        var success = await _addressClient.DeleteAddressAsync(addressId, cancellationToken);

        return new List<McpToolContent>
        {
            new McpToolContent
            {
                Type = "text",
                Text = JsonSerializer.Serialize(new { success, message = success ? "Address deleted successfully" : "Address not found or could not be deleted" }, new JsonSerializerOptions { WriteIndented = true })
            }
        };
    }
}
