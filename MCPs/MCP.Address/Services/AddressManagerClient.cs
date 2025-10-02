using Microsoft.Extensions.Logging;
using System.Text;
using System.Text.Json;

namespace MCP.Address.Services;

/// <summary>
/// HTTP client for communicating with the Address Manager
/// </summary>
public class AddressManagerClient : IAddressManagerClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<AddressManagerClient> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public AddressManagerClient(IHttpClientFactory httpClientFactory, ILogger<AddressManagerClient> logger)
    {
        _httpClient = httpClientFactory.CreateClient("Address");
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };
    }

    /// <summary>
    /// Gets all addresses from the Address Manager
    /// </summary>
    public async Task<List<AddressEntityDto>> GetAllAddressesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Fetching all addresses from Address Manager");
            
            var response = await _httpClient.GetAsync("/api/Address", cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var addresses = JsonSerializer.Deserialize<List<AddressEntityDto>>(json, _jsonOptions) ?? new List<AddressEntityDto>();
            
            _logger.LogDebug("Retrieved {Count} addresses from Address Manager", addresses.Count);
            return addresses;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching all addresses from Address Manager");
            throw;
        }
    }

    /// <summary>
    /// Gets a specific address by ID
    /// </summary>
    public async Task<AddressEntityDto?> GetAddressByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Fetching address {Id} from Address Manager", id);
            
            var response = await _httpClient.GetAsync($"/api/Address/{id}", cancellationToken);
            
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogDebug("Address {Id} not found", id);
                return null;
            }
            
            response.EnsureSuccessStatusCode();
            
            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var address = JsonSerializer.Deserialize<AddressEntityDto>(json, _jsonOptions);
            
            _logger.LogDebug("Retrieved address {Id} from Address Manager", id);
            return address;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching address {Id} from Address Manager", id);
            throw;
        }
    }

    /// <summary>
    /// Gets an address by composite key (connection string)
    /// </summary>
    public async Task<AddressEntityDto?> GetAddressByCompositeKeyAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Fetching address by connection string from Address Manager");

            var url = $"/api/Address/composite/{Uri.EscapeDataString(connectionString)}";

            var response = await _httpClient.GetAsync(url, cancellationToken);

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogDebug("Address with connection string not found");
                return null;
            }

            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var address = JsonSerializer.Deserialize<AddressEntityDto>(json, _jsonOptions);

            _logger.LogDebug("Retrieved address by connection string from Address Manager");
            return address;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching address by connection string from Address Manager");
            throw;
        }
    }

    /// <summary>
    /// Gets addresses by version
    /// </summary>
    public async Task<List<AddressEntityDto>> GetAddressesByVersionAsync(string version, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Fetching addresses by version {Version} from Address Manager", version);
            
            var response = await _httpClient.GetAsync($"/api/Address/version/{Uri.EscapeDataString(version)}", cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var addresses = JsonSerializer.Deserialize<List<AddressEntityDto>>(json, _jsonOptions) ?? new List<AddressEntityDto>();
            
            _logger.LogDebug("Retrieved {Count} addresses by version {Version} from Address Manager", addresses.Count, version);
            return addresses;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching addresses by version {Version} from Address Manager", version);
            throw;
        }
    }

    /// <summary>
    /// Gets addresses by name
    /// </summary>
    public async Task<List<AddressEntityDto>> GetAddressesByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Fetching addresses by name {Name} from Address Manager", name);
            
            var response = await _httpClient.GetAsync($"/api/Address/name/{Uri.EscapeDataString(name)}", cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var addresses = JsonSerializer.Deserialize<List<AddressEntityDto>>(json, _jsonOptions) ?? new List<AddressEntityDto>();
            
            _logger.LogDebug("Retrieved {Count} addresses by name {Name} from Address Manager", addresses.Count, name);
            return addresses;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching addresses by name {Name} from Address Manager", name);
            throw;
        }
    }

    /// <summary>
    /// Gets addresses by connection string
    /// </summary>
    public async Task<List<AddressEntityDto>> GetAddressesByConnectionStringAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Fetching addresses by connection string from Address Manager");

            var response = await _httpClient.GetAsync($"/api/Address/connectionString/{Uri.EscapeDataString(connectionString)}", cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var addresses = JsonSerializer.Deserialize<List<AddressEntityDto>>(json, _jsonOptions) ?? new List<AddressEntityDto>();

            _logger.LogDebug("Retrieved {Count} addresses by connection string from Address Manager", addresses.Count);
            return addresses;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching addresses by connection string from Address Manager");
            throw;
        }
    }

    /// <summary>
    /// Validates a connection string format
    /// </summary>
    public async Task<ConnectionStringValidationResult> ValidateConnectionStringAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Validating connection string with Address Manager");

            var request = new { connectionString };
            var json = JsonSerializer.Serialize(request, _jsonOptions);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("/api/Address/validate-connection-string", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<ConnectionStringValidationResult>(responseJson, _jsonOptions) ?? new ConnectionStringValidationResult();

            _logger.LogDebug("Connection string validation completed. Valid: {IsValid}", result.IsValid);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating connection string with Address Manager");
            throw;
        }
    }

    /// <summary>
    /// Tests connectivity to an address
    /// </summary>
    public async Task<ConnectionTestResult> TestConnectionAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Testing connection with Address Manager");

            var request = new { connectionString };
            var json = JsonSerializer.Serialize(request, _jsonOptions);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("/api/Address/test-connection", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<ConnectionTestResult>(responseJson, _jsonOptions) ?? new ConnectionTestResult();

            _logger.LogDebug("Connection test completed. Successful: {IsSuccessful}", result.IsSuccessful);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error testing connection with Address Manager");
            throw;
        }
    }

    /// <summary>
    /// Gets paged addresses from the Address Manager
    /// </summary>
    public async Task<PagedAddressResult> GetPagedAddressesAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Fetching paged addresses from Address Manager. Page: {Page}, PageSize: {PageSize}", page, pageSize);

            var response = await _httpClient.GetAsync($"/api/Address/paged?page={page}&pageSize={pageSize}", cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<PagedAddressResult>(json, _jsonOptions) ?? new PagedAddressResult();

            _logger.LogDebug("Retrieved {Count} addresses (Page {Page}/{TotalPages})", result.Data.Count, result.Page, result.TotalPages);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching paged addresses from Address Manager. Page: {Page}, PageSize: {PageSize}", page, pageSize);
            throw;
        }
    }

    /// <summary>
    /// Checks if an address exists by ID
    /// </summary>
    public async Task<bool> AddressExistsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Checking if address {Id} exists in Address Manager", id);

            var response = await _httpClient.GetAsync($"/api/Address/{id}/exists", cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var exists = JsonSerializer.Deserialize<bool>(json, _jsonOptions);

            _logger.LogDebug("Address {Id} exists: {Exists}", id, exists);
            return exists;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if address {Id} exists in Address Manager", id);
            throw;
        }
    }

    /// <summary>
    /// Creates a new address
    /// </summary>
    public async Task<AddressEntityDto> CreateAddressAsync(AddressEntityDto address, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Creating address in Address Manager. Version: {Version}, Name: {Name}", address.Version, address.Name);

            var json = JsonSerializer.Serialize(address, _jsonOptions);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("/api/Address", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            var created = JsonSerializer.Deserialize<AddressEntityDto>(responseJson, _jsonOptions) ?? throw new InvalidOperationException("Failed to deserialize created address");

            _logger.LogDebug("Successfully created address {Id} in Address Manager", created.Id);
            return created;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating address in Address Manager. Version: {Version}, Name: {Name}", address.Version, address.Name);
            throw;
        }
    }

    /// <summary>
    /// Updates an existing address
    /// </summary>
    public async Task<AddressEntityDto> UpdateAddressAsync(Guid id, AddressEntityDto address, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Updating address {Id} in Address Manager. Version: {Version}, Name: {Name}", id, address.Version, address.Name);

            var json = JsonSerializer.Serialize(address, _jsonOptions);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PutAsync($"/api/Address/{id}", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            var updated = JsonSerializer.Deserialize<AddressEntityDto>(responseJson, _jsonOptions) ?? throw new InvalidOperationException("Failed to deserialize updated address");

            _logger.LogDebug("Successfully updated address {Id} in Address Manager", updated.Id);
            return updated;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating address {Id} in Address Manager", id);
            throw;
        }
    }

    /// <summary>
    /// Deletes an address
    /// </summary>
    public async Task<bool> DeleteAddressAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Deleting address {Id} from Address Manager", id);

            var response = await _httpClient.DeleteAsync($"/api/Address/{id}", cancellationToken);

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogDebug("Address {Id} not found for deletion", id);
                return false;
            }

            response.EnsureSuccessStatusCode();

            _logger.LogDebug("Successfully deleted address {Id} from Address Manager", id);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting address {Id} from Address Manager", id);
            throw;
        }
    }
}
