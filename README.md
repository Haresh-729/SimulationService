# SimulationService — .NET 8 Microservice

A simulation microservice for testing **APISIX API Gateway** routing, auth middleware, and plugin configuration. No database required — uses an in-memory seeded store.

---

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8)

---

## Run

```bash
cd SimulationService
dotnet run
```

Service starts on **http://localhost:5050**

- Swagger UI → http://localhost:5050/swagger
- Health check → http://localhost:5050/api/health

---

## Seeded Credentials

| Username | Password  | Role  |
|----------|-----------|-------|
| admin    | admin123  | admin |
| alice    | alice123  | user  |
| bob      | bob123    | user  |

---

## Route Map (21 routes)

### 🔓 Public (no auth required)
| Method | Route              | Description         |
|--------|--------------------|---------------------|
| POST   | /api/auth/login    | Get JWT token       |
| POST   | /api/auth/register | Register new user   |
| GET    | /api/health        | Health check        |

### 🔑 Authenticated (any valid JWT)
| Method | Route                         | Description              |
|--------|-------------------------------|--------------------------|
| GET    | /api/auth/me                  | Current user profile     |
| GET    | /api/products                 | List products (paginated)|
| GET    | /api/products/{id}            | Get product by ID        |
| GET    | /api/products/{id}/stock      | Get product stock level  |
| GET    | /api/categories               | List all categories      |
| GET    | /api/categories/{id}          | Get category by ID       |
| GET    | /api/categories/{id}/products | Products in category     |
| GET    | /api/orders/my                | My orders                |
| GET    | /api/orders/{id}              | Get order by ID          |
| POST   | /api/orders                   | Place new order          |
| DELETE | /api/orders/{id}              | Cancel order             |

### 🛡️ Admin only (role: admin)
| Method | Route                     | Description           |
|--------|---------------------------|-----------------------|
| GET    | /api/stats                | Service statistics    |
| POST   | /api/products             | Create product        |
| PUT    | /api/products/{id}        | Update product        |
| DELETE | /api/products/{id}        | Soft-delete product   |
| GET    | /api/orders               | All orders (paginated)|
| PATCH  | /api/orders/{id}/status   | Update order status   |
| POST   | /api/categories           | Create category       |
| PUT    | /api/categories/{id}      | Update category       |
| DELETE | /api/categories/{id}      | Delete category       |
| GET    | /api/users                | List all users        |
| GET    | /api/users/{id}           | Get user by ID        |
| PUT    | /api/users/{id}           | Update user           |
| DELETE | /api/users/{id}           | Deactivate user       |

---

## Quick Test with curl

```bash
# 1. Login (get token)
TOKEN=$(curl -s -X POST http://localhost:5050/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"admin123"}' | jq -r '.data.token')

# 2. Use token
curl http://localhost:5050/api/products \
  -H "Authorization: Bearer $TOKEN"

# 3. Place an order (get a product ID first)
PRODUCT_ID=$(curl -s http://localhost:5050/api/products \
  -H "Authorization: Bearer $TOKEN" | jq -r '.data[0].id')

curl -X POST http://localhost:5050/api/orders \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d "{\"shippingAddress\":\"123 Test St\",\"items\":[{\"productId\":\"$PRODUCT_ID\",\"quantity\":1}]}"
```

---

## APISIX Gateway Config Notes

- **Upstream**: `http://<pod-ip>:5050`
- **Health check path**: `/api/health`
- **JWT Consumer key**: same secret as `Jwt:Key` in `appsettings.json`
- **Pass-through auth**: route all traffic, let the service validate the JWT
- **Centralized auth**: use APISIX `jwt-auth` plugin with the same secret, strip/forward headers as needed
