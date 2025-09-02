# IP Info Web API

A simple REST API for retrieving IP address information.

## Requirements

- .NET 8.0 SDK

## Getting Started

1. Clone the repository
2. Navigate to the project folder
3. Run the application:

```bash
cd IPInfoWebAPI
dotnet run
```

4. Open your browser and go to `http://localhost:5000` to see the Swagger documentation

## API Endpoints

- `GET /api/ipinfo/lookup/{ipAddress}` - Get information about a specific IP address
- `GET /api/ipinfo/current` - Get information about your current IP address
- `POST /api/ipinfo/bulk` - Get information for multiple IP addresses
- `POST /api/ipinfo/validate` - Validate an IP address format

## Configuration

You can add an ipinfo.io API token in `appsettings.json`:

```json
"IpInfo": {
  "ApiToken": "your-token-here"
}
```

## Features

- IP address lookup with caching
- Rate limiting (100 requests/minute)
- Swagger documentation
- Error handling
- Health check endpoint