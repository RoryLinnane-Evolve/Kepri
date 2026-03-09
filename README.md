# Kepri API

A comprehensive Solar PV Plant Management System that provides real-time monitoring, automated battery optimization, and multi-inverter support for residential and commercial solar installations.

## 🌟 Features

### Core Functionality
- **Multi-Inverter Support**: Seamlessly manage Huawei and Solis inverters through a unified API
- **Real-time Monitoring**: Continuous data collection every 5 minutes for battery SOC, PV power, grid import/export, and load consumption
- **Automated Battery Optimization**: Intelligent charging/discharging based on day/night electricity rates
- **Time Series Analytics**: Historical data analysis with customizable granularity (minute, hour, day, week, month, year)
- **Geolocation Integration**: Automatic location description resolution using GeoApify
- **Solar Forecasting**: Integration with Solcast API for weather-based solar predictions

### Technical Features
- **RESTful API**: Clean, documented endpoints with Swagger/OpenAPI integration
- **JWT Authentication**: Secure role-based access control
- **Redis Caching**: High-performance data caching for improved response times
- **Background Jobs**: Automated data collection and battery optimization scheduling using Quartz
- **Multi-tenancy**: Support for customers, installers, and administrators
- **Docker Support**: Containerized deployment with docker-compose
- **PostgreSQL Database**: Robust data storage with Entity Framework Core

## 🏗️ Architecture

### Project Structure
```
├── Kepri.API/              # Web API layer
│   ├── Controllers/         # API controllers
│   ├── Models/             # Request/response models
│   └── Properties/         # Application settings
├── Kepri.Domain/           # Domain models and entities
│   ├── DBModels/           # Database models
│   ├── Entities/           # Business entities
│   └── Schemas/            # Request/response schemas
├── Kepri.Infrastructure/   # Infrastructure layer
│   ├── BackgroundJobs/     # Scheduled tasks
│   ├── Caching/           # Redis caching services
│   ├── DB/                # Database contexts
│   ├── Inverters/         # Inverter implementations
│   └── Services/          # Business services
└── Kepri.Tests/           # Unit tests
```

### Key Components

#### Inverter Factory Pattern
The system uses a factory pattern to create inverter instances:
- **HuaweiInverter**: Handles Huawei FusionSolar inverters
- **SolisInverter**: Manages Solis Cloud inverters
- **BaseInverter**: Common functionality for all inverter types

#### Background Services
- **AnalyticsCollectionService**: Collects real-time data every 5 minutes
- **ChargingPlannerJob**: Optimizes battery charging based on electricity rates
- **Quartz Scheduler**: Manages all scheduled tasks

## 🚀 Getting Started

### Prerequisites
- .NET 8.0 SDK
- PostgreSQL 13+ with TimescaleDB extension
- Redis 6.0+
- Docker & Docker Compose (optional)

### Installation

1. **Clone the repository**
```bash
git clone https://github.com/your-org/kepri-api.git
cd kepri-api
```

2. **Configure Settings**
Copy and configure the application settings:
```bash
cp Kepri.API/appsettings.json Kepri.API/appsettings.Development.json
```

Update the configuration in `appsettings.Development.json`:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=kepri;Username=your_user;Password=your_password",
    "Redis": "localhost:6379"
  },
  "Authentication": {
    "JwtSecret": "your-secret-key-here",
    "ValidIssuer": "kepri-api",
    "ValidAudience": "kepri-client"
  },
  "Geoapify": {
    "ApiKey": "your-geoapify-api-key"
  },
  "CianLogin": {
    "userName": "your-username",
    "systemCode": "your-system-code"
  },
  "Crypto": {
    "Key": "your-32-byte-base64-key",
    "IV": "your-16-byte-base64-iv"
  }
}
```

3. **Database Setup**
```bash
# Install Entity Framework CLI
dotnet tool install --global dotnet-ef

# Create and apply migrations
dotnet ef database update --project Kepri.API
```

4. **Run with Docker (Recommended)**
```bash
# Start Redis
docker-compose up -d redis

# Run the API
dotnet run --project Kepri.API
```

5. **Alternative: Run Everything with Docker**
```bash
docker-compose up -d
```

## 📖 API Documentation

### Authentication
All endpoints require JWT authentication except for login/registration:
```bash
# Login to get JWT token
curl -X POST "http://localhost:5000/api/auth/login" \
  -H "Content-Type: application/json" \
  -d '{"email": "user@example.com", "password": "password"}'

# Use token in subsequent requests
curl -X GET "http://localhost:5000/api/pvplant" \
  -H "Authorization: Bearer YOUR_JWT_TOKEN"
```

### Key Endpoints

#### PV Plant Management
- `GET /api/pvplant/{id}` - Get plant details
- `POST /api/pvplant` - Create new plant
- `PUT /api/pvplant` - Update plant configuration
- `DELETE /api/pvplant/{id}` - Delete plant

#### Real-time Data
- `GET /api/pvplant/{id}/realtime` - Get current plant data
- `POST /api/timeseries` - Get historical data with filters

#### Time Series Analytics
```json
{
  "from": "2024-01-01T00:00:00Z",
  "to": "2024-01-31T23:59:59Z",
  "plantId": "plant-uuid",
  "granularity": "day",
  "pvPower": true,
  "batterySOC": true,
  "loadPower": true
}
```

### API Documentation
Visit `http://localhost:5000` when running the API to access the Swagger UI documentation.

## 🔧 Configuration

### Supported Inverter Types
1. **Huawei FusionSolar** (InverterTypeId: 1)
   - Requires system code, username, IP address, and plant codes
   - Supports both V6 and V7 API versions

2. **Solis Cloud** (InverterTypeId: 2)
   - Requires API key and secret
   - Automatic station and inverter discovery

### Battery Optimization
The system automatically optimizes battery charging/discharging based on:
- Electricity rate schedules (day/night rates)
- Solar forecast data
- Battery capacity and charge rates
- Historical consumption patterns

## 🛠️ Development

### Running Tests
```bash
dotnet test Kepri.Tests/
```

### Database Migrations
```bash
# Add new migration
dotnet ef migrations add MigrationName --project Kepri.API

# Apply migrations
dotnet ef database update --project Kepri.API
```

### Adding New Inverter Types
1. Create new inverter class inheriting from `BaseInverter`
2. Implement required methods: `GetRealTimeData()`, `SetNightChargeDischargeJobs()`
3. Add to `InverterFactory.CreateInverter()` switch statement
4. Create corresponding database model for inverter-specific details

## 🔐 Security

- JWT-based authentication with role-based authorization
- Sensitive data encryption using AES-256
- Input validation and sanitization
- CORS configuration for web clients
- Secure password hashing

## 📊 Monitoring & Observability

- Structured logging with Serilog
- Health checks for database and Redis
- Performance metrics collection
- Error tracking and alerting
- Background job monitoring

## 🐳 Docker Deployment

### Production Deployment
```bash
# Build and run production containers
docker-compose -f docker-compose.prod.yml up -d

# View logs
docker-compose logs -f kepri-api
```

### Environment Variables
- `ASPNETCORE_ENVIRONMENT`: Set to "Production" for production
- `ConnectionStrings__DefaultConnection`: Database connection string
- `ConnectionStrings__Redis`: Redis connection string
- `Authentication__JwtSecret`: JWT signing secret

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch: `git checkout -b feature/new-feature`
3. Commit changes: `git commit -m 'Add new feature'`
4. Push to branch: `git push origin feature/new-feature`
5. Submit a pull request

## 📞 Support

For support and questions:
- Create an issue on GitHub
- Email: support@kepri.com
- Documentation: [docs.kepri.com](https://docs.kepri.com)

## 🎯 Roadmap

- [ ] Integration with additional inverter manufacturers
- [ ] Mobile app for real-time monitoring
- [ ] Advanced analytics and reporting
- [ ] Energy trading marketplace integration
- [ ] Machine learning for predictive maintenance
- [ ] Multi-language support