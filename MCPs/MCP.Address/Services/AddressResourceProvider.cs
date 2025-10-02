using Microsoft.Extensions.Logging;
using Shared.MCP.Interfaces;
using Shared.MCP.Models;
using System.Text.Json;

namespace MCP.Address.Services;

/// <summary>
/// Provides MCP resources for address management operations
/// </summary>
public class AddressResourceProvider : IMcpResourceProvider
{
    private readonly IAddressManagerClient _addressClient;
    private readonly ILogger<AddressResourceProvider> _logger;

    public AddressResourceProvider(IAddressManagerClient addressClient, ILogger<AddressResourceProvider> logger)
    {
        _addressClient = addressClient;
        _logger = logger;
    }

    /// <summary>
    /// Lists all available address resources
    /// </summary>
    public Task<ListResourcesResponse> ListResourcesAsync(ListResourcesRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Listing address resources");

        var resources = new List<McpResource>
        {
            new McpResource
            {
                Uri = "address://templates/connection-strings",
                Name = "Connection String Templates",
                Description = "Common connection string templates for various address types",
                MimeType = "application/json"
            },
            new McpResource
            {
                Uri = "address://examples/configurations",
                Name = "Address Configuration Examples",
                Description = "Example address configurations for different scenarios",
                MimeType = "application/json"
            },
            new McpResource
            {
                Uri = "address://guides/troubleshooting",
                Name = "Connection Troubleshooting Guide",
                Description = "Guide for troubleshooting address connection issues",
                MimeType = "text/markdown"
            },
            new McpResource
            {
                Uri = "address://schemas/validation-rules",
                Name = "Address Validation Rules",
                Description = "Rules and patterns for validating address configurations",
                MimeType = "application/json"
            },
            new McpResource
            {
                Uri = "address://docs/best-practices",
                Name = "Address Management Best Practices",
                Description = "Best practices for managing address configurations",
                MimeType = "text/markdown"
            }
        };

        _logger.LogDebug("Listed {Count} address resources", resources.Count);

        return Task.FromResult(new ListResourcesResponse
        {
            Resources = resources
        });
    }

    /// <summary>
    /// Reads the content of a specific address resource
    /// </summary>
    public async Task<ReadResourceResponse> ReadResourceAsync(ReadResourceRequest request, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Reading address resource: {Uri}", request.Uri);

        try
        {
            var content = request.Uri switch
            {
                "address://templates/connection-strings" => await GetConnectionStringTemplates(),
                "address://examples/configurations" => await GetConfigurationExamples(),
                "address://guides/troubleshooting" => await GetTroubleshootingGuide(),
                "address://schemas/validation-rules" => await GetValidationRules(),
                "address://docs/best-practices" => await GetBestPractices(),
                _ => throw new ArgumentException($"Unknown resource URI: {request.Uri}")
            };

            return new ReadResourceResponse
            {
                Contents = new List<McpResourceContent> { content }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading address resource: {Uri}", request.Uri);
            throw;
        }
    }

    /// <summary>
    /// Checks if a resource exists
    /// </summary>
    public Task<bool> ResourceExistsAsync(string uri, CancellationToken cancellationToken = default)
    {
        var validUris = new[]
        {
            "address://templates/connection-strings",
            "address://examples/configurations",
            "address://guides/troubleshooting",
            "address://schemas/validation-rules",
            "address://docs/best-practices"
        };

        return Task.FromResult(validUris.Contains(uri));
    }

    private Task<McpResourceContent> GetConnectionStringTemplates()
    {
        var templates = new
        {
            database = new
            {
                sqlServer = "Server={server};Database={database};Trusted_Connection=true;",
                mysql = "Server={server};Database={database};Uid={username};Pwd={password};",
                postgresql = "Host={host};Database={database};Username={username};Password={password};",
                oracle = "Data Source={host}:{port}/{service};User Id={username};Password={password};"
            },
            messaging = new
            {
                rabbitmq = "amqp://{username}:{password}@{host}:{port}/{vhost}",
                kafka = "{host}:{port}",
                azureServiceBus = "Endpoint=sb://{namespace}.servicebus.windows.net/;SharedAccessKeyName={keyName};SharedAccessKey={key}",
                amazonSqs = "https://sqs.{region}.amazonaws.com/{accountId}/{queueName}"
            },
            storage = new
            {
                azureBlob = "DefaultEndpointsProtocol=https;AccountName={accountName};AccountKey={accountKey};EndpointSuffix=core.windows.net",
                amazonS3 = "https://s3.{region}.amazonaws.com/{bucketName}",
                ftp = "ftp://{username}:{password}@{host}:{port}/{path}",
                sftp = "sftp://{username}:{password}@{host}:{port}/{path}"
            },
            api = new
            {
                rest = "https://{host}:{port}/api/{version}",
                graphql = "https://{host}:{port}/graphql",
                soap = "https://{host}:{port}/soap/{service}",
                grpc = "{host}:{port}"
            }
        };

        var content = new McpResourceContent
        {
            Uri = "address://templates/connection-strings",
            MimeType = "application/json",
            Text = JsonSerializer.Serialize(templates, new JsonSerializerOptions { WriteIndented = true })
        };

        return Task.FromResult(content);
    }

    private Task<McpResourceContent> GetConfigurationExamples()
    {
        var examples = new
        {
            examples = new[]
            {
                new
                {
                    name = "SQL Server Database",
                    version = "1.0",
                    description = "Connection to SQL Server database",
                    connectionString = "Server=localhost;Database=MyApp;Trusted_Connection=true;",
                    payload = JsonSerializer.Serialize(new { timeout = 30, pooling = true }),
                    notes = "Uses Windows authentication for local development"
                },
                new
                {
                    name = "RabbitMQ Message Queue",
                    version = "1.0",
                    description = "Connection to RabbitMQ message broker",
                    connectionString = "amqp://guest:guest@localhost:5672/",
                    payload = JsonSerializer.Serialize(new { exchange = "events", routingKey = "user.created" }),
                    notes = "Default guest credentials for local development"
                },
                new
                {
                    name = "Azure Blob Storage",
                    version = "1.0",
                    description = "Connection to Azure Blob Storage",
                    connectionString = "DefaultEndpointsProtocol=https;AccountName=myaccount;AccountKey=mykey;EndpointSuffix=core.windows.net",
                    payload = JsonSerializer.Serialize(new { container = "documents", accessTier = "Hot" }),
                    notes = "Production storage account with hot access tier"
                },
                new
                {
                    name = "REST API Endpoint",
                    version = "2.0",
                    description = "Connection to external REST API",
                    connectionString = "https://api.example.com/v2",
                    payload = JsonSerializer.Serialize(new { apiKey = "{API_KEY}", timeout = 5000, retries = 3 }),
                    notes = "API key should be stored in secure configuration"
                }
            }
        };

        var content = new McpResourceContent
        {
            Uri = "address://examples/configurations",
            MimeType = "application/json",
            Text = JsonSerializer.Serialize(examples, new JsonSerializerOptions { WriteIndented = true })
        };

        return Task.FromResult(content);
    }

    private Task<McpResourceContent> GetTroubleshootingGuide()
    {
        var guide = @"# Address Connection Troubleshooting Guide

## Common Connection Issues

### Database Connections

#### SQL Server
- **Issue**: Login failed for user
  - **Solution**: Check username/password, ensure SQL Server authentication is enabled
  - **Test**: Use SQL Server Management Studio to verify credentials

- **Issue**: Server not found or not accessible
  - **Solution**: Verify server name, check network connectivity, ensure SQL Server is running
  - **Test**: Use `telnet {server} 1433` to test connectivity

#### MySQL
- **Issue**: Access denied for user
  - **Solution**: Check user privileges, verify host permissions
  - **Test**: Use MySQL Workbench or command line client

#### PostgreSQL
- **Issue**: Connection refused
  - **Solution**: Check pg_hba.conf configuration, verify PostgreSQL is listening
  - **Test**: Use psql command line tool

### Message Queue Connections

#### RabbitMQ
- **Issue**: Connection refused
  - **Solution**: Verify RabbitMQ is running, check port 5672
  - **Test**: Access management UI at http://localhost:15672

#### Azure Service Bus
- **Issue**: Unauthorized access
  - **Solution**: Verify connection string, check access policies
  - **Test**: Use Service Bus Explorer

### Storage Connections

#### Azure Blob Storage
- **Issue**: Authentication failed
  - **Solution**: Verify account name and key, check connection string format
  - **Test**: Use Azure Storage Explorer

#### Amazon S3
- **Issue**: Access denied
  - **Solution**: Check IAM permissions, verify bucket policies
  - **Test**: Use AWS CLI with `aws s3 ls`

### API Connections

#### REST APIs
- **Issue**: 401 Unauthorized
  - **Solution**: Verify API key, check authentication headers
  - **Test**: Use Postman or curl to test endpoint

- **Issue**: 404 Not Found
  - **Solution**: Verify endpoint URL, check API version
  - **Test**: Check API documentation for correct endpoints

## General Troubleshooting Steps

1. **Verify Connection String Format**
   - Check for typos in server names, usernames, passwords
   - Ensure proper encoding of special characters
   - Validate against known working examples

2. **Test Network Connectivity**
   - Use ping to test basic connectivity
   - Use telnet to test specific ports
   - Check firewall rules and security groups

3. **Verify Credentials**
   - Test credentials using native tools
   - Check for expired passwords or certificates
   - Verify user permissions and access levels

4. **Check Service Status**
   - Ensure target service is running
   - Check service logs for errors
   - Verify service configuration

5. **Review Security Settings**
   - Check SSL/TLS requirements
   - Verify certificate validity
   - Review authentication methods

## Tools for Testing

- **Database**: SQL Server Management Studio, MySQL Workbench, pgAdmin
- **Message Queues**: RabbitMQ Management UI, Azure Service Bus Explorer
- **Storage**: Azure Storage Explorer, AWS CLI, S3 Browser
- **APIs**: Postman, curl, Insomnia
- **Network**: ping, telnet, nslookup, tracert

## Getting Help

If you continue to experience issues:
1. Check the service-specific documentation
2. Review connection logs for detailed error messages
3. Contact the system administrator or service provider
4. Use the address validation tools to verify configuration";

        var content = new McpResourceContent
        {
            Uri = "address://guides/troubleshooting",
            MimeType = "text/markdown",
            Text = guide
        };

        return Task.FromResult(content);
    }

    private Task<McpResourceContent> GetValidationRules()
    {
        var rules = new
        {
            connectionStringPatterns = new
            {
                sqlServer = @"^Server=.+;Database=.+;(Trusted_Connection=true|User Id=.+;Password=.+);?.*$",
                mysql = @"^Server=.+;Database=.+;Uid=.+;Pwd=.+;?.*$",
                postgresql = @"^Host=.+;Database=.+;Username=.+;Password=.+;?.*$",
                oracle = @"^Data Source=.+;User Id=.+;Password=.+;?.*$",
                rabbitmq = @"^amqp://.+:.+@.+:\d+/.*$",
                azureServiceBus = @"^Endpoint=sb://.+\.servicebus\.windows\.net/;SharedAccessKeyName=.+;SharedAccessKey=.+$",
                azureBlob = @"^DefaultEndpointsProtocol=https;AccountName=.+;AccountKey=.+;EndpointSuffix=core\.windows\.net$",
                httpUrl = @"^https?://.+$"
            },
            validationRules = new[]
            {
                "Connection strings must not contain plain text passwords in production",
                "Use environment variables or secure configuration for sensitive data",
                "Validate connection string format before saving",
                "Test connectivity before deploying to production",
                "Use connection pooling for database connections",
                "Implement retry logic for transient failures",
                "Set appropriate timeout values",
                "Use SSL/TLS for secure connections"
            },
            securityGuidelines = new[]
            {
                "Never store credentials in source code",
                "Use managed identities when possible",
                "Rotate credentials regularly",
                "Limit connection string access to authorized users",
                "Monitor connection usage and failures",
                "Use least privilege principle for database users",
                "Encrypt connection strings at rest",
                "Audit connection string access"
            }
        };

        var content = new McpResourceContent
        {
            Uri = "address://schemas/validation-rules",
            MimeType = "application/json",
            Text = JsonSerializer.Serialize(rules, new JsonSerializerOptions { WriteIndented = true })
        };

        return Task.FromResult(content);
    }

    private Task<McpResourceContent> GetBestPractices()
    {
        var practices = @"# Address Management Best Practices

## Connection String Management

### Security
- **Never hardcode credentials** in connection strings
- Use **environment variables** or **secure configuration** for sensitive data
- Implement **credential rotation** policies
- Use **managed identities** when available (Azure, AWS)
- **Encrypt connection strings** at rest

### Organization
- Use **consistent naming conventions** for address entities
- Group related addresses by **environment** (dev, test, prod)
- Document **purpose and usage** for each address
- Maintain **version history** for configuration changes

### Testing
- **Validate connection strings** before deployment
- Implement **health checks** for all addresses
- Test **failover scenarios** regularly
- Monitor **connection performance** and reliability

## Configuration Patterns

### Environment-Specific Addresses
```json
{
  ""development"": {
    ""database"": ""Server=localhost;Database=MyApp_Dev;Trusted_Connection=true;"",
    ""messageQueue"": ""amqp://guest:guest@localhost:5672/""
  },
  ""production"": {
    ""database"": ""Server=prod-db;Database=MyApp;User Id={DB_USER};Password={DB_PASSWORD};"",
    ""messageQueue"": ""amqp://{MQ_USER}:{MQ_PASSWORD}@prod-mq:5672/""
  }
}
```

### Connection Pooling
- Configure **appropriate pool sizes** for database connections
- Set **connection timeouts** based on expected response times
- Monitor **pool utilization** and adjust as needed
- Use **connection multiplexing** for high-throughput scenarios

### Retry Policies
- Implement **exponential backoff** for transient failures
- Set **maximum retry attempts** to prevent infinite loops
- Use **circuit breaker patterns** for external services
- Log **retry attempts** for monitoring and debugging

## Monitoring and Observability

### Metrics to Track
- Connection **success/failure rates**
- **Response times** and latency
- **Connection pool utilization**
- **Error rates** by connection type

### Alerting
- Set up alerts for **connection failures**
- Monitor **unusual connection patterns**
- Alert on **credential expiration**
- Track **performance degradation**

### Logging
- Log **connection attempts** and results
- Include **correlation IDs** for tracing
- **Sanitize logs** to remove sensitive data
- Implement **structured logging** for better analysis

## Deployment Strategies

### Blue-Green Deployments
- Test new addresses in **staging environment**
- Validate connectivity before **switching traffic**
- Keep **rollback plan** ready
- Monitor **post-deployment metrics**

### Canary Releases
- Route **small percentage** of traffic to new addresses
- Monitor **error rates** and performance
- Gradually **increase traffic** if successful
- **Rollback immediately** if issues detected

### Configuration Management
- Use **infrastructure as code** for address management
- Version control **all configuration changes**
- Implement **approval workflows** for production changes
- Maintain **audit trails** for compliance

## Troubleshooting

### Common Issues
- **Network connectivity** problems
- **Authentication failures**
- **Timeout issues**
- **SSL/TLS certificate** problems

### Diagnostic Tools
- Use **connection testing tools** regularly
- Implement **health check endpoints**
- Monitor **network latency** and packet loss
- Check **firewall and security group** configurations

### Recovery Procedures
- Document **incident response** procedures
- Maintain **emergency contact** information
- Keep **backup connection strings** ready
- Practice **disaster recovery** scenarios

## Compliance and Governance

### Data Protection
- Classify **data sensitivity levels**
- Implement **data encryption** in transit and at rest
- Follow **data residency** requirements
- Maintain **data lineage** documentation

### Access Control
- Implement **role-based access** control
- Use **principle of least privilege**
- Regular **access reviews** and audits
- **Multi-factor authentication** for sensitive operations

### Documentation
- Maintain **up-to-date documentation**
- Document **dependencies** and relationships
- Keep **runbooks** for common operations
- **Training materials** for team members";

        var content = new McpResourceContent
        {
            Uri = "address://docs/best-practices",
            MimeType = "text/markdown",
            Text = practices
        };

        return Task.FromResult(content);
    }
}
