using Microsoft.Extensions.Logging;
using Shared.MCP.Interfaces;
using Shared.MCP.Models;
using System.Text.Json;

namespace MCP.Address.Services;

/// <summary>
/// Provides MCP prompts for address management operations
/// </summary>
public class AddressPromptProvider : IMcpPromptProvider
{
    private readonly IAddressManagerClient _addressClient;
    private readonly ILogger<AddressPromptProvider> _logger;

    public AddressPromptProvider(IAddressManagerClient addressClient, ILogger<AddressPromptProvider> logger)
    {
        _addressClient = addressClient;
        _logger = logger;
    }

    /// <summary>
    /// Lists all available address prompts
    /// </summary>
    public Task<ListPromptsResponse> ListPromptsAsync(ListPromptsRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Listing address prompts");

        var prompts = new List<McpPrompt>
        {
            new McpPrompt
            {
                Name = "generate-connection-string",
                Description = "Generate a connection string for a specific service type",
                Arguments = new List<McpPromptArgument>
                {
                    new McpPromptArgument
                    {
                        Name = "service_type",
                        Description = "Type of service (database, messaging, storage, api)",
                        Required = true
                    },
                    new McpPromptArgument
                    {
                        Name = "provider",
                        Description = "Specific provider (sqlserver, mysql, postgresql, rabbitmq, etc.)",
                        Required = true
                    },
                    new McpPromptArgument
                    {
                        Name = "environment",
                        Description = "Target environment (development, staging, production)",
                        Required = false
                    }
                }
            },
            new McpPrompt
            {
                Name = "troubleshoot-connection",
                Description = "Get troubleshooting guidance for connection issues",
                Arguments = new List<McpPromptArgument>
                {
                    new McpPromptArgument
                    {
                        Name = "error_message",
                        Description = "The error message or description of the issue",
                        Required = true
                    },
                    new McpPromptArgument
                    {
                        Name = "connection_type",
                        Description = "Type of connection (database, api, messaging, storage)",
                        Required = true
                    },
                    new McpPromptArgument
                    {
                        Name = "provider",
                        Description = "Specific provider or technology",
                        Required = false
                    }
                }
            },
            new McpPrompt
            {
                Name = "validate-address-config",
                Description = "Validate and provide feedback on address configuration",
                Arguments = new List<McpPromptArgument>
                {
                    new McpPromptArgument
                    {
                        Name = "connection_string",
                        Description = "The connection string to validate",
                        Required = true
                    },
                    new McpPromptArgument
                    {
                        Name = "intended_use",
                        Description = "Intended use case (production, development, testing)",
                        Required = false
                    }
                }
            },
            new McpPrompt
            {
                Name = "optimize-address-performance",
                Description = "Get recommendations for optimizing address performance",
                Arguments = new List<McpPromptArgument>
                {
                    new McpPromptArgument
                    {
                        Name = "address_type",
                        Description = "Type of address (database, api, messaging, storage)",
                        Required = true
                    },
                    new McpPromptArgument
                    {
                        Name = "current_config",
                        Description = "Current configuration or connection string",
                        Required = true
                    },
                    new McpPromptArgument
                    {
                        Name = "performance_issues",
                        Description = "Description of performance issues experienced",
                        Required = false
                    }
                }
            },
            new McpPrompt
            {
                Name = "security-review",
                Description = "Review address configuration for security best practices",
                Arguments = new List<McpPromptArgument>
                {
                    new McpPromptArgument
                    {
                        Name = "connection_string",
                        Description = "The connection string to review",
                        Required = true
                    },
                    new McpPromptArgument
                    {
                        Name = "environment",
                        Description = "Target environment (development, staging, production)",
                        Required = true
                    },
                    new McpPromptArgument
                    {
                        Name = "compliance_requirements",
                        Description = "Any specific compliance requirements (GDPR, HIPAA, SOX, etc.)",
                        Required = false
                    }
                }
            },
            new McpPrompt
            {
                Name = "migration-guidance",
                Description = "Get guidance for migrating from one address configuration to another",
                Arguments = new List<McpPromptArgument>
                {
                    new McpPromptArgument
                    {
                        Name = "source_config",
                        Description = "Current address configuration",
                        Required = true
                    },
                    new McpPromptArgument
                    {
                        Name = "target_provider",
                        Description = "Target provider or technology to migrate to",
                        Required = true
                    },
                    new McpPromptArgument
                    {
                        Name = "migration_constraints",
                        Description = "Any constraints or requirements for the migration",
                        Required = false
                    }
                }
            }
        };

        _logger.LogDebug("Listed {Count} address prompts", prompts.Count);

        return Task.FromResult(new ListPromptsResponse
        {
            Prompts = prompts
        });
    }

    /// <summary>
    /// Gets a specific prompt with arguments applied
    /// </summary>
    public async Task<GetPromptResponse> GetPromptAsync(GetPromptRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting address prompt: {Name}", request.Name);

        try
        {
            var messages = request.Name switch
            {
                "generate-connection-string" => await GenerateConnectionStringPrompt(request.Arguments),
                "troubleshoot-connection" => await TroubleshootConnectionPrompt(request.Arguments),
                "validate-address-config" => await ValidateAddressConfigPrompt(request.Arguments),
                "optimize-address-performance" => await OptimizeAddressPerformancePrompt(request.Arguments),
                "security-review" => await SecurityReviewPrompt(request.Arguments),
                "migration-guidance" => await MigrationGuidancePrompt(request.Arguments),
                _ => throw new ArgumentException($"Unknown prompt: {request.Name}")
            };

            return new GetPromptResponse
            {
                Description = $"Address management prompt: {request.Name}",
                Messages = messages
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting address prompt: {Name}", request.Name);
            throw;
        }
    }

    /// <summary>
    /// Checks if a prompt exists
    /// </summary>
    public Task<bool> PromptExistsAsync(string name, CancellationToken cancellationToken = default)
    {
        var validPrompts = new[]
        {
            "generate-connection-string",
            "troubleshoot-connection", 
            "validate-address-config",
            "optimize-address-performance",
            "security-review",
            "migration-guidance"
        };

        return Task.FromResult(validPrompts.Contains(name));
    }

    private Task<List<McpPromptMessage>> GenerateConnectionStringPrompt(Dictionary<string, object>? arguments)
    {
        var serviceType = arguments?.GetValueOrDefault("service_type")?.ToString() ?? "database";
        var provider = arguments?.GetValueOrDefault("provider")?.ToString() ?? "sqlserver";
        var environment = arguments?.GetValueOrDefault("environment")?.ToString() ?? "development";

        var prompt = $@"Generate a connection string for the following requirements:

**Service Type**: {serviceType}
**Provider**: {provider}
**Environment**: {environment}

Please provide:
1. A properly formatted connection string template
2. Explanation of each parameter
3. Security considerations for {environment} environment
4. Example values (use placeholders for sensitive data)
5. Common configuration options and their purposes

For {environment} environment, ensure:
- Appropriate security settings
- Recommended timeout values
- Connection pooling configuration (if applicable)
- SSL/TLS requirements

Include any provider-specific best practices and common pitfalls to avoid.";

        var messages = new List<McpPromptMessage>
        {
            new McpPromptMessage
            {
                Role = "user",
                Content = new McpPromptContent
                {
                    Type = "text",
                    Text = prompt
                }
            }
        };

        return Task.FromResult(messages);
    }

    private Task<List<McpPromptMessage>> TroubleshootConnectionPrompt(Dictionary<string, object>? arguments)
    {
        var errorMessage = arguments?.GetValueOrDefault("error_message")?.ToString() ?? "Connection failed";
        var connectionType = arguments?.GetValueOrDefault("connection_type")?.ToString() ?? "database";
        var provider = arguments?.GetValueOrDefault("provider")?.ToString() ?? "";

        var prompt = $@"Help troubleshoot this connection issue:

**Error Message**: {errorMessage}
**Connection Type**: {connectionType}
**Provider**: {provider}

Please provide:
1. Analysis of the error message
2. Most likely causes of this specific error
3. Step-by-step troubleshooting guide
4. Diagnostic commands or tools to use
5. Common solutions for this type of error
6. Prevention strategies

Include:
- Network connectivity checks
- Authentication verification steps
- Configuration validation
- Service status verification
- Log analysis guidance

Prioritize solutions from most common to least common causes.";

        var messages = new List<McpPromptMessage>
        {
            new McpPromptMessage
            {
                Role = "user",
                Content = new McpPromptContent
                {
                    Type = "text",
                    Text = prompt
                }
            }
        };

        return Task.FromResult(messages);
    }

    private Task<List<McpPromptMessage>> ValidateAddressConfigPrompt(Dictionary<string, object>? arguments)
    {
        var connectionString = arguments?.GetValueOrDefault("connection_string")?.ToString() ?? "";
        var intendedUse = arguments?.GetValueOrDefault("intended_use")?.ToString() ?? "general";

        var prompt = $@"Validate this address configuration:

**Connection String**: {connectionString}
**Intended Use**: {intendedUse}

Please analyze and provide:
1. Format validation results
2. Security assessment
3. Performance considerations
4. Best practice compliance
5. Recommendations for improvement
6. Potential issues or risks

Check for:
- Proper syntax and format
- Security vulnerabilities (exposed credentials, weak encryption)
- Performance settings (timeouts, pooling)
- Environment-appropriate configuration
- Missing or suboptimal parameters

Provide specific recommendations for the {intendedUse} use case.";

        var messages = new List<McpPromptMessage>
        {
            new McpPromptMessage
            {
                Role = "user",
                Content = new McpPromptContent
                {
                    Type = "text",
                    Text = prompt
                }
            }
        };

        return Task.FromResult(messages);
    }

    private Task<List<McpPromptMessage>> OptimizeAddressPerformancePrompt(Dictionary<string, object>? arguments)
    {
        var addressType = arguments?.GetValueOrDefault("address_type")?.ToString() ?? "database";
        var currentConfig = arguments?.GetValueOrDefault("current_config")?.ToString() ?? "";
        var performanceIssues = arguments?.GetValueOrDefault("performance_issues")?.ToString() ?? "";

        var prompt = $@"Optimize performance for this address configuration:

**Address Type**: {addressType}
**Current Configuration**: {currentConfig}
**Performance Issues**: {performanceIssues}

Please provide:
1. Performance analysis of current configuration
2. Specific optimization recommendations
3. Configuration parameter tuning suggestions
4. Connection pooling optimization
5. Timeout and retry strategy improvements
6. Monitoring and alerting recommendations

Focus on:
- Connection efficiency
- Resource utilization
- Latency reduction
- Throughput improvement
- Error rate minimization
- Scalability considerations

Include before/after configuration examples and expected performance improvements.";

        var messages = new List<McpPromptMessage>
        {
            new McpPromptMessage
            {
                Role = "user",
                Content = new McpPromptContent
                {
                    Type = "text",
                    Text = prompt
                }
            }
        };

        return Task.FromResult(messages);
    }

    private Task<List<McpPromptMessage>> SecurityReviewPrompt(Dictionary<string, object>? arguments)
    {
        var connectionString = arguments?.GetValueOrDefault("connection_string")?.ToString() ?? "";
        var environment = arguments?.GetValueOrDefault("environment")?.ToString() ?? "production";
        var complianceRequirements = arguments?.GetValueOrDefault("compliance_requirements")?.ToString() ?? "";

        var prompt = $@"Perform a security review of this address configuration:

**Connection String**: {connectionString}
**Environment**: {environment}
**Compliance Requirements**: {complianceRequirements}

Please analyze and provide:
1. Security vulnerability assessment
2. Compliance gap analysis
3. Credential management review
4. Encryption and transport security evaluation
5. Access control recommendations
6. Audit and monitoring suggestions

Security checklist:
- Credential exposure risks
- Encryption in transit and at rest
- Authentication method security
- Network security considerations
- Principle of least privilege
- Credential rotation policies
- Audit trail requirements

Provide specific remediation steps for any identified issues, prioritized by risk level.";

        var messages = new List<McpPromptMessage>
        {
            new McpPromptMessage
            {
                Role = "user",
                Content = new McpPromptContent
                {
                    Type = "text",
                    Text = prompt
                }
            }
        };

        return Task.FromResult(messages);
    }

    private Task<List<McpPromptMessage>> MigrationGuidancePrompt(Dictionary<string, object>? arguments)
    {
        var sourceConfig = arguments?.GetValueOrDefault("source_config")?.ToString() ?? "";
        var targetProvider = arguments?.GetValueOrDefault("target_provider")?.ToString() ?? "";
        var migrationConstraints = arguments?.GetValueOrDefault("migration_constraints")?.ToString() ?? "";

        var prompt = $@"Provide migration guidance for this address configuration change:

**Source Configuration**: {sourceConfig}
**Target Provider**: {targetProvider}
**Migration Constraints**: {migrationConstraints}

Please provide:
1. Migration strategy and approach
2. Configuration mapping between source and target
3. Data migration considerations
4. Testing and validation plan
5. Rollback strategy
6. Timeline and milestone recommendations

Include:
- Pre-migration preparation steps
- Configuration conversion guide
- Compatibility considerations
- Performance impact assessment
- Security implications
- Downtime minimization strategies
- Post-migration validation checklist

Address any specific constraints and provide alternative approaches if needed.";

        var messages = new List<McpPromptMessage>
        {
            new McpPromptMessage
            {
                Role = "user",
                Content = new McpPromptContent
                {
                    Type = "text",
                    Text = prompt
                }
            }
        };

        return Task.FromResult(messages);
    }
}
