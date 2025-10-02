using System.Text.Json.Serialization;

namespace MCP.Address.Services;

/// <summary>
/// Interface for communicating with the Address Manager via HTTP
/// </summary>
public interface IAddressManagerClient
{
    /// <summary>
    /// Gets all addresses from the Address Manager
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of address entities</returns>
    Task<List<AddressEntityDto>> GetAllAddressesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a specific address by ID
    /// </summary>
    /// <param name="id">Address ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Address entity or null if not found</returns>
    Task<AddressEntityDto?> GetAddressByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an address by composite key (connection string)
    /// </summary>
    /// <param name="connectionString">Connection string</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Address entity or null if not found</returns>
    Task<AddressEntityDto?> GetAddressByCompositeKeyAsync(string connectionString, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets addresses by version
    /// </summary>
    /// <param name="version">Version</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of address entities</returns>
    Task<List<AddressEntityDto>> GetAddressesByVersionAsync(string version, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets addresses by name
    /// </summary>
    /// <param name="name">Address name</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of address entities</returns>
    Task<List<AddressEntityDto>> GetAddressesByNameAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets addresses by connection string
    /// </summary>
    /// <param name="connectionString">Connection string</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of address entities</returns>
    Task<List<AddressEntityDto>> GetAddressesByConnectionStringAsync(string connectionString, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates a connection string format
    /// </summary>
    /// <param name="connectionString">Connection string to validate</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Validation result</returns>
    Task<ConnectionStringValidationResult> ValidateConnectionStringAsync(string connectionString, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tests connectivity to an address
    /// </summary>
    /// <param name="connectionString">Connection string to test</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Connection test result</returns>
    Task<ConnectionTestResult> TestConnectionAsync(string connectionString, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets paged addresses from the Address Manager
    /// </summary>
    /// <param name="page">Page number (1-based)</param>
    /// <param name="pageSize">Page size (1-100)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Paged address result</returns>
    Task<PagedAddressResult> GetPagedAddressesAsync(int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if an address exists by ID
    /// </summary>
    /// <param name="id">Address ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if address exists</returns>
    Task<bool> AddressExistsAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new address
    /// </summary>
    /// <param name="address">Address entity to create</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Created address entity</returns>
    Task<AddressEntityDto> CreateAddressAsync(AddressEntityDto address, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing address
    /// </summary>
    /// <param name="id">Address ID</param>
    /// <param name="address">Address entity with updated data</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated address entity</returns>
    Task<AddressEntityDto> UpdateAddressAsync(Guid id, AddressEntityDto address, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes an address
    /// </summary>
    /// <param name="id">Address ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if deleted successfully</returns>
    Task<bool> DeleteAddressAsync(Guid id, CancellationToken cancellationToken = default);
}

/// <summary>
/// DTO for address entity data
/// </summary>
public class AddressEntityDto
{
    public Guid Id { get; set; }
    public string Version { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ConnectionString { get; set; } = string.Empty;
    public string? Payload { get; set; }
    public Guid SchemaId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public string CompositeKey => ConnectionString;
}

/// <summary>
/// Connection string validation result
/// </summary>
public class ConnectionStringValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public string? ConnectionType { get; set; }
}

/// <summary>
/// Connection test result
/// </summary>
public class ConnectionTestResult
{
    public bool IsSuccessful { get; set; }
    public string Message { get; set; } = string.Empty;
    public TimeSpan ResponseTime { get; set; }
    public Dictionary<string, object> Details { get; set; } = new();
}

/// <summary>
/// Paged address result
/// </summary>
public class PagedAddressResult
{
    public List<AddressEntityDto> Data { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
}
