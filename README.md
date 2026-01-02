# Vector Search Demo - Setup Guide

## Prerequisites

- .NET 10 SDK
- Docker Desktop
- OpenAI API Key

## Quick Setup

### 1. Start Qdrant Vector Database

```bash
docker run -d -p 6333:6333 -p 6334:6334 --name qdrant qdrant/qdrant
```

Verify it's running:

```bash
docker ps
```

Access dashboard: http://localhost:6333/dashboard

### 2. Configure API Key

Update `appsettings.json`:

```json
"OpenAIApiKey": "sk-proj-YOUR-KEY-HERE"
```

Get your key: https://platform.openai.com/api-keys

### 3. Run the Application

```bash
dotnet restore
dotnet run
```

API will be available at: http://localhost:5000/swagger

### 4. Seed Database

POST to: http://localhost:5000/api/products/seed

### 5. Test Search

POST to: http://localhost:5000/api/products/search

```json
{
  "query": "affordable laptop for students",
  "limit": 5
}
```

## Stop/Remove Docker Container

```bash
# Stop
docker stop qdrant

# Remove
docker rm qdrant

# Restart
docker restart qdrant
```




