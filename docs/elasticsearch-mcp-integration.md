# Elasticsearch MCP Server Integration Documentation

## Overview

This document provides comprehensive documentation for the Elasticsearch MCP (Model Context Protocol) Server integration with Claude Desktop in the Design96 project environment.

## Integration Status: ✅ COMPLETE

**Date Completed:** October 2, 2025  
**Integration Type:** Docker-based stdio protocol  
**Status:** Ready for use

## System Architecture

### Infrastructure Components

1. **Kubernetes Elasticsearch Cluster**
   - **Namespace:** `design959-infrastructure`
   - **Deployment:** `design959-elasticsearch`
   - **Image:** `docker.elastic.co/elasticsearch/elasticsearch:8.11.0`
   - **Cluster Name:** `design959-cluster`
   - **Node Name:** `design959-node`

2. **Port Forwarding**
   - **Local Port:** `9200`
   - **Target Port:** `9200`
   - **Protocol:** HTTP
   - **Access URL:** `http://localhost:9200`

3. **Docker Desktop**
   - **Status:** Running
   - **MCP Server Image:** `docker.elastic.co/mcp/elasticsearch:latest`
   - **Protocol:** stdio

## Elasticsearch Configuration

### Security Settings
```yaml
# Security is DISABLED for development environment
xpack.security.enabled: "false"
xpack.security.enrollment.enabled: "false"
xpack.security.http.ssl.enabled: "false"
xpack.security.transport.ssl.enabled: "false"
```

### Network Configuration
```yaml
# CORS enabled for cross-origin requests
http.cors.enabled: "true"
# Single-node discovery
discovery.type: "single-node"
```

### Resource Allocation
```yaml
# Memory settings
ES_JAVA_OPTS: "-Xms512m -Xmx512m"
# Container resources
requests:
  memory: "512Mi"
  cpu: "250m"
limits:
  memory: "1Gi"
  cpu: "500m"
```

## MCP Server Configuration

### Docker Command
```bash
docker run -i --rm \
  -e ES_URL=http://host.docker.internal:9200 \
  docker.elastic.co/mcp/elasticsearch \
  stdio
```

### Claude Desktop Configuration
**File Location:** `%APPDATA%\Claude\claude_desktop_config.json`

```json
{
  "mcpServers": {
    "schema-manager": {
      "command": "C:\\Users\\Administrator\\source\\repos\\Design96\\MCPs\\MCP.Schema\\bin\\Debug\\net9.0\\MCP.Schema.exe",
      "args": [],
      "env": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      },
      "cwd": "C:\\Users\\Administrator\\source\\repos\\Design96\\MCPs\\MCP.Schema\\bin\\Debug\\net9.0"
    },
    "address-manager": {
      "command": "C:\\Users\\Administrator\\source\\repos\\Design96\\MCPs\\MCP.Address\\bin\\Debug\\net9.0\\MCP.Address.exe",
      "args": [],
      "env": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      },
      "cwd": "C:\\Users\\Administrator\\source\\repos\\Design96\\MCPs\\MCP.Address\\bin\\Debug\\net9.0"
    },
    "elasticsearch-mcp-server": {
      "command": "docker",
      "args": [
        "run", "-i", "--rm",
        "-e", "ES_URL",
        "docker.elastic.co/mcp/elasticsearch",
        "stdio"
      ],
      "env": {
        "ES_URL": "http://host.docker.internal:9200"
      }
    }
  }
}
```

## Environment Variables

### Required Variables
| Variable | Value | Description |
|----------|-------|-------------|
| `ES_URL` | `http://host.docker.internal:9200` | Elasticsearch cluster URL accessible from Docker |

### Optional Variables (Not Used)
| Variable | Status | Reason |
|----------|--------|---------|
| `ES_API_KEY` | Not required | Security disabled in Elasticsearch |
| `ES_USERNAME` | Not required | Security disabled in Elasticsearch |
| `ES_PASSWORD` | Not required | Security disabled in Elasticsearch |
| `ES_SSL_SKIP_VERIFY` | Not required | SSL/TLS disabled in Elasticsearch |

## Available Tools

The Elasticsearch MCP server provides the following tools in Claude Desktop:

### 1. `list_indices`
- **Purpose:** List all available Elasticsearch indices
- **Usage:** "List all my Elasticsearch indices"

### 2. `get_mappings`
- **Purpose:** Get field mappings for a specific Elasticsearch index
- **Usage:** "Show me the mapping for the [index-name] index"

### 3. `search`
- **Purpose:** Perform an Elasticsearch search with query DSL
- **Usage:** "Search for documents in [index-name] where [field] contains [value]"

### 4. `esql`
- **Purpose:** Perform ES|QL queries
- **Usage:** "Run an ES|QL query to analyze my data"

### 5. `get_shards`
- **Purpose:** Get shard information for all or specific indices
- **Usage:** "Show me shard information for my indices"

## Network Configuration

### Docker Network Access
- **Host Resolution:** `host.docker.internal:9200`
- **Reason:** Allows Docker container to access host's port-forwarded services
- **Alternative:** `localhost:9200` (may not work from within Docker container)

### Kubernetes Service
```yaml
apiVersion: v1
kind: Service
metadata:
  name: design959-elasticsearch
  namespace: design959-infrastructure
  annotations:
    port-forward.design959.io/ports: "9200"
    port-forward.design959.io/description: "Elasticsearch search and analytics"
spec:
  type: ClusterIP
  ports:
  - name: http
    port: 9200
    targetPort: 9200
    protocol: TCP
```

## Cache Management

### Cache Cleanup Performed
The following Claude Desktop cache directories were cleaned during setup:

- ✅ Cache
- ✅ Code Cache
- ✅ GPUCache
- ✅ DawnGraphiteCache
- ✅ DawnWebGPUCache
- ✅ Session Storage
- ✅ Local Storage
- ✅ Network cache
- ✅ logs
- ✅ Crashpad
- ✅ blob_storage
- ✅ sentry
- ✅ Shared Dictionary
- ✅ DIPS & DIPS-wal
- ✅ SharedStorage & SharedStorage-wal

### Configuration Backup
- **Backup File:** `claude_desktop_config.json.backup.20251002-103123`
- **Location:** `%APPDATA%\Claude\`

## Verification Steps

### 1. Elasticsearch Health Check
```bash
curl -X GET "http://localhost:9200/_cluster/health"
```

**Expected Response:**
```json
{
  "cluster_name": "design959-cluster",
  "status": "yellow",
  "timed_out": false,
  "number_of_nodes": 1,
  "number_of_data_nodes": 1,
  "active_primary_shards": 30,
  "active_shards": 30,
  "relocating_shards": 0,
  "initializing_shards": 0
}
```

### 2. Docker Image Verification
```bash
docker images | grep elasticsearch
```

**Expected Output:**
```
docker.elastic.co/mcp/elasticsearch   latest   <image-id>   <timestamp>   <size>
```

### 3. Claude Desktop Configuration Test
1. Restart Claude Desktop
2. Verify 3 MCP servers are loaded:
   - schema-manager
   - address-manager
   - elasticsearch-mcp-server

## Troubleshooting

### Common Issues

1. **Connection Refused**
   - **Cause:** Port forwarding not active
   - **Solution:** Ensure `kubectl port-forward` is running

2. **Docker Container Cannot Reach Elasticsearch**
   - **Cause:** Using `localhost` instead of `host.docker.internal`
   - **Solution:** Use `host.docker.internal:9200` in ES_URL

3. **Claude Desktop Not Loading MCP Server**
   - **Cause:** Configuration syntax error or cache issues
   - **Solution:** Validate JSON syntax and restart Claude Desktop

### Logs and Debugging

1. **Elasticsearch Logs:**
   ```bash
   kubectl logs -n design959-infrastructure deployment/design959-elasticsearch
   ```

2. **Docker MCP Server Logs:**
   ```bash
   docker run --rm -e ES_URL=http://host.docker.internal:9200 docker.elastic.co/mcp/elasticsearch stdio
   ```

## Security Considerations

### Current Security Posture
- ⚠️ **Development Environment:** Security is disabled for ease of development
- ⚠️ **No Authentication:** Elasticsearch accepts all connections
- ⚠️ **No Encryption:** HTTP traffic is unencrypted

### Production Recommendations
- ✅ Enable X-Pack security
- ✅ Configure API key authentication
- ✅ Enable SSL/TLS encryption
- ✅ Implement network segmentation
- ✅ Configure proper RBAC

## Version Information

| Component | Version |
|-----------|---------|
| Elasticsearch | 8.11.0 |
| MCP Server | 0.4.5 |
| Docker Image | latest |
| Claude Desktop | Current |
| Kubernetes | Current cluster version |

## Support and Maintenance

### Regular Maintenance Tasks
1. Monitor Elasticsearch cluster health
2. Update MCP server image periodically
3. Review and rotate authentication credentials (when security is enabled)
4. Monitor disk usage and clean up old indices

### Contact Information
- **Project:** Design96
- **Environment:** Development
- **Documentation Date:** October 2, 2025
