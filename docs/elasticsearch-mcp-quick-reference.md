# Elasticsearch MCP Server - Quick Reference

## 🚀 Quick Start Commands

### Start Elasticsearch MCP Server (Manual Test)
```bash
docker run -i --rm -e ES_URL=http://host.docker.internal:9200 docker.elastic.co/mcp/elasticsearch stdio
```

### Check Elasticsearch Health
```bash
# PowerShell
Invoke-WebRequest -Uri "http://localhost:9200/_cluster/health" -Method GET

# Expected: Status 200, cluster_name: "design959-cluster"
```

### Restart Claude Desktop
1. Close Claude Desktop completely
2. Restart application
3. Verify 3 MCP servers load: schema-manager, address-manager, elasticsearch-mcp-server

## 📋 Key Configuration Settings

### Elasticsearch Connection
- **URL:** `http://host.docker.internal:9200`
- **Authentication:** None (security disabled)
- **SSL:** Disabled
- **Cluster:** design959-cluster

### Claude Desktop Config Location
```
%APPDATA%\Claude\claude_desktop_config.json
```

### MCP Server Entry
```json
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
```

## 🛠️ Available Tools in Claude

| Tool | Purpose | Example Usage |
|------|---------|---------------|
| `list_indices` | List all indices | "List all my Elasticsearch indices" |
| `get_mappings` | Get field mappings | "Show me the mapping for the logs index" |
| `search` | Search documents | "Search for errors in the logs index" |
| `esql` | Run ES\|QL queries | "Run an ES\|QL query to count documents by date" |
| `get_shards` | Shard information | "Show me shard information for my indices" |

## 🔧 Troubleshooting

### Issue: Connection Refused
**Solution:** Check port forwarding is active
```bash
kubectl port-forward -n design959-infrastructure svc/design959-elasticsearch 9200:9200
```

### Issue: Docker Can't Reach Elasticsearch
**Solution:** Use `host.docker.internal:9200` not `localhost:9200`

### Issue: Claude Desktop Won't Load MCP Server
**Solution:** 
1. Validate JSON syntax in config file
2. Restart Claude Desktop
3. Check Docker Desktop is running

## 📁 Important File Locations

| File | Location |
|------|----------|
| Claude Config | `%APPDATA%\Claude\claude_desktop_config.json` |
| Config Backup | `%APPDATA%\Claude\claude_desktop_config.json.backup.20251002-103123` |
| K8s Elasticsearch | `k8s/09-observability/elasticsearch.yaml` |
| Documentation | `docs/elasticsearch-mcp-integration.md` |

## 🔍 Verification Checklist

- [ ] Docker Desktop running
- [ ] Elasticsearch pod running in K8s
- [ ] Port forward 9200:9200 active
- [ ] Elasticsearch health check returns 200
- [ ] Docker image `docker.elastic.co/mcp/elasticsearch:latest` downloaded
- [ ] Claude Desktop config updated with 3 MCP servers
- [ ] Claude Desktop restarted
- [ ] Can ask Claude to "List all my Elasticsearch indices"

## 🎯 Integration Status

✅ **COMPLETE** - Ready for use  
📅 **Date:** October 2, 2025  
🔧 **Protocol:** stdio via Docker  
🔒 **Security:** Disabled (development environment)  
📊 **Servers:** 3 MCP servers configured
