# Order Payment Service

> **Production-ready REST API** для обработки платежей по заказам с поддержкой высокой нагрузки, идемпотентности и отказоустойчивости.

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4)](https://dotnet.microsoft.com/)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-336791)](https://www.postgresql.org/)
[![Docker](https://img.shields.io/badge/Docker-Ready-2496ED)](https://www.docker.com/)
[![License](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

---

## 📋 Содержание

- [Архитектура](#-архитектура)
- [Технологический стек](#-технологический-стек)
- [Быстрый старт](#-быстрый-старт)
- [API Reference](#-api-reference)
- [Ключевые технические решения](#-ключевые-технические-решения)
- [Тестирование](#-тестирование)
- [Мониторинг и Health Checks](#-мониторинг-и-health-checks)

---

## 🏗 Архитектура

### Модульный монолит + Clean Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                        API Gateway Layer                        │
│    (Middleware: Auth, RateLimiting, ExceptionHandling, Logs)   │
└─────────────────────────────────────────────────────────────────┘
                                 │
        ┌────────────────────────┼────────────────────────┐
        ▼                        ▼                        ▼
┌───────────────┐       ┌───────────────┐       ┌───────────────┐
│    Identity   │       │    Orders     │       │   Payments    │
│    Module     │       │    Module     │       │    Module     │
├───────────────┤       ├───────────────┤       ├───────────────┤
│ • Api         │       │ • Api         │       │ • Api         │
│ • Application │       │ • Application │       │ • Application │
│ • Domain      │       │ • Domain      │       │ • Domain      │
│ • Infra       │       │ • Infra       │       │ • Infra       │
└───────────────┘       └───────────────┘       └───────────────┘
        │                        │                        │
        └────────────────────────┼────────────────────────┘
                                 ▼
┌─────────────────────────────────────────────────────────────────┐
│                    Shared Infrastructure                         │
│         (DbContext, UnitOfWork, Caching, JWT, Clock)            │
└─────────────────────────────────────────────────────────────────┘
                                 │
                                 ▼
                    ┌───────────────────────┐
                    │  PostgreSQL + Redis   │
                    └───────────────────────┘
```

### Почему такая архитектура?

| Решение | Обоснование |
|---------|-------------|
| **Модульный монолит** | Баланс между простотой развёртывания и чёткими границами модулей. Легко извлечь в микросервисы при необходимости |
| **Clean Architecture** | Изоляция бизнес-логики от инфраструктуры, тестируемость, соблюдение SOLID |
| **CQRS (lite)** | Разделение Commands/Queries через MediatR для читаемости и масштабируемости |
| **Domain-Driven Design** | Rich Domain Models с инкапсуляцией бизнес-правил |

---

## 🛠 Технологический стек

| Компонент | Технология | Назначение |
|-----------|------------|------------|
| **Runtime** | .NET 8 | LTS, производительность, Native AOT ready |
| **Database** | PostgreSQL 16 | ACID, надёжность, JSON поддержка |
| **ORM** | EF Core 8 | Code-first, миграции, оптимизация запросов |
| **Caching** | Redis / In-Memory | Идемпотентность, сессии |
| **Logging** | Serilog | Структурированное логирование |
| **Validation** | FluentValidation | Декларативная валидация |
| **Testing** | xUnit + Testcontainers | Unit + Integration тесты |
| **Resilience** | Polly | Circuit Breaker, Retry, Timeout |

---

## 🚀 Быстрый старт

### Требования

- Docker & Docker Compose
- .NET 8 SDK (для локальной разработки)

### Запуск через Docker

```bash
# Клонировать репозиторий
git clone https://github.com/your-username/OrderPaymentService.git
cd OrderPaymentService

# Запустить все сервисы
docker-compose up -d

# API доступен на http://localhost:5001
# Swagger UI: http://localhost:5001/swagger
```

### Запуск локально

```bash
# Запустить только инфраструктуру
docker-compose up -d postgres redis

# Запустить API
cd src/OrderPaymentService.Api
dotnet run

# API доступен на http://localhost:5000
```

### Переменные окружения

| Переменная | Описание | По умолчанию |
|------------|----------|--------------|
| `ConnectionStrings__Database` | PostgreSQL connection string | - |
| `ConnectionStrings__Redis` | Redis connection string | - |
| `Jwt__Secret` | JWT signing key (min 32 chars) | - |
| `Jwt__Issuer` | JWT issuer | OrderPaymentService |
| `Jwt__Audience` | JWT audience | OrderPaymentService |
| `RateLimiting__PermitLimit` | Requests per window | 100 |
| `RateLimiting__WindowSeconds` | Rate limit window | 60 |

---

## 📚 API Reference

### Аутентификация

#### Регистрация
```http
POST /api/auth/register
Content-Type: application/json

{
  "email": "user@example.com",
  "password": "SecurePass123!"
}
```

#### Вход
```http
POST /api/auth/login
Content-Type: application/json

{
  "email": "user@example.com",
  "password": "SecurePass123!"
}

Response:
{
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "expiresAt": "2024-01-01T12:00:00Z"
}
```

### Заказы

#### Создание заказа
```http
POST /api/orders
Authorization: Bearer <token>
Content-Type: application/json

{
  "amount": 150.00,
  "currency": "USD"
}

Response: 201 Created
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "userId": "...",
  "amount": 150.00,
  "currency": "USD",
  "status": "Created",
  "createdAt": "2024-01-01T10:00:00Z"
}
```

#### Получение заказа
```http
GET /api/orders/{orderId}
Authorization: Bearer <token>

Response: 200 OK
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "status": "Created",
  ...
}
```

### Платежи

#### Инициация платежа
```http
POST /api/orders/{orderId}/payments
Authorization: Bearer <token>
Idempotency-Key: unique-request-id-123

Response: 201 Created
{
  "id": "660e8400-e29b-41d4-a716-446655440001",
  "orderId": "550e8400-e29b-41d4-a716-446655440000",
  "amount": 150.00,
  "status": "Pending",
  "createdAt": "2024-01-01T10:05:00Z"
}
```

#### Подтверждение платежа
```http
POST /api/payments/{paymentId}/confirm
Authorization: Bearer <token>
Idempotency-Key: confirm-unique-key-456

Response: 200 OK
{
  "id": "660e8400-e29b-41d4-a716-446655440001",
  "status": "Successful",
  "externalTransactionId": "TXN-123456",
  "processedAt": "2024-01-01T10:05:30Z"
}
```

#### Получение платежей по заказу
```http
GET /api/orders/{orderId}/payments
Authorization: Bearer <token>

Response: 200 OK
[
  {
    "id": "...",
    "status": "Failed",
    "failureReason": "Insufficient funds"
  },
  {
    "id": "...",
    "status": "Successful"
  }
]
```

### Коды ошибок

| HTTP Code | Описание |
|-----------|----------|
| `400` | Validation Error — некорректные данные |
| `401` | Unauthorized — отсутствует/невалидный токен |
| `403` | Forbidden — нет доступа к ресурсу |
| `404` | Not Found — ресурс не найден |
| `409` | Conflict — конфликт состояния (заказ уже оплачен) |
| `429` | Too Many Requests — превышен лимит запросов |
| `500` | Internal Error — внутренняя ошибка сервера |

### Формат ошибки

```json
{
  "error": "Order.CannotPay",
  "message": "Order cannot be paid. Current status: Paid",
  "traceId": "00-abc123..."
}
```

---

## 🔐 Ключевые технические решения

### 1. Защита от двойного списания (Race Condition Prevention)

**Проблема:** Два параллельных запроса на оплату одного заказа могут привести к двойному списанию.

**Решение:** Комбинация оптимистичной блокировки + транзакционной изоляции

```
┌─────────────────────────────────────────────────────────────────┐
│                    Payment Confirmation Flow                     │
├─────────────────────────────────────────────────────────────────┤
│                                                                  │
│  Request 1 ──┬──► BEGIN TRANSACTION                             │
│              │    SELECT ... FOR UPDATE (lock order row)        │
│              │    Check: order.status == Created? ✓             │
│              │    Check: no successful payment? ✓               │
│              │    Call Payment Gateway                          │
│              │    UPDATE payment SET status = 'Successful'      │
│              │    UPDATE order SET status = 'Paid'              │
│              │    COMMIT ───────────────────────────► Success   │
│              │                                                  │
│  Request 2 ──┴──► BEGIN TRANSACTION                             │
│                   SELECT ... FOR UPDATE (waits for lock)        │
│                   ─────────────────────────────────────►        │
│                   Check: order.status == Paid? ✗                │
│                   ROLLBACK ─────────────────────► Conflict 409  │
│                                                                  │
└─────────────────────────────────────────────────────────────────┘
```

**Реализация:**

```csharp
// 1. RowVersion для Optimistic Concurrency
public class Order : AggregateRoot<Guid>
{
    public byte[] RowVersion { get; private set; }
}

// 2. EF Core configuration
builder.Property(o => o.RowVersion)
    .IsRowVersion()
    .IsConcurrencyToken();

// 3. Transaction isolation
await _unitOfWork.BeginTransactionAsync(IsolationLevel.Serializable);

// 4. Double-check в транзакции
if (await _paymentRepository.HasSuccessfulPaymentAsync(orderId))
    throw new ConflictException("Order already paid");
```

### 2. Идемпотентность запросов

**Проблема:** Сетевые сбои приводят к retry-запросам, создающим дубликаты.

**Решение:** `Idempotency-Key` header + кэширование результатов в Redis

```
┌─────────────────────────────────────────────────────────────────┐
│                    Idempotency Flow                              │
├─────────────────────────────────────────────────────────────────┤
│                                                                  │
│  Request (Key: "abc-123")                                       │
│         │                                                        │
│         ▼                                                        │
│  ┌─────────────┐    Cache Miss    ┌───────────────────┐         │
│  │    Redis    │ ───────────────► │  Execute Handler  │         │
│  │   Lookup    │                  │  Create Payment   │         │
│  └─────────────┘                  └─────────┬─────────┘         │
│         │                                   │                    │
│    Cache Hit                                ▼                    │
│         │                         ┌───────────────────┐         │
│         ▼                         │  Store in Redis   │         │
│  ┌─────────────┐                  │  TTL: 24 hours    │         │
│  │   Return    │ ◄────────────────┴───────────────────┘         │
│  │   Cached    │                                                 │
│  │   Result    │                                                 │
│  └─────────────┘                                                 │
│                                                                  │
└─────────────────────────────────────────────────────────────────┘
```

**Использование:**

```bash
# Первый запрос — создаёт платёж
curl -X POST /api/orders/{id}/payments \
  -H "Idempotency-Key: payment-abc-123" \
  -H "Authorization: Bearer <token>"

# Повторный запрос — возвращает тот же результат (из кэша)
curl -X POST /api/orders/{id}/payments \
  -H "Idempotency-Key: payment-abc-123" \
  -H "Authorization: Bearer <token>"
```

### 3. Rate Limiting

**Защита от DDoS и злоупотреблений:**

```
┌─────────────────────────────────────────────────────────────────┐
│                    Rate Limiting Policies                        │
├─────────────────────────────────────────────────────────────────┤
│                                                                  │
│  Policy: "fixed" (Global)                                       │
│  ├── Algorithm: Fixed Window                                    │
│  ├── Limit: 100 requests / 60 seconds                          │
│  └── Partition: User ID or IP Address                          │
│                                                                  │
│  Policy: "payment" (Payment endpoints)                          │
│  ├── Algorithm: Sliding Window                                  │
│  ├── Limit: 10 requests / 60 seconds                           │
│  ├── Segments: 6 (10-second windows)                           │
│  └── Partition: User ID or IP Address                          │
│                                                                  │
└─────────────────────────────────────────────────────────────────┘
```

**Response при превышении:**

```http
HTTP/1.1 429 Too Many Requests
Retry-After: 30

{
  "error": "Rate limit exceeded",
  "retryAfter": 30
}
```

### 4. Circuit Breaker для платёжного провайдера

**Проблема:** Недоступность внешнего провайдера не должна деградировать весь сервис.

**Решение:** Polly Resilience Pipeline

```
┌─────────────────────────────────────────────────────────────────┐
│                 Payment Gateway Resilience                       │
├─────────────────────────────────────────────────────────────────┤
│                                                                  │
│  Request ──► Timeout (10s) ──► Retry (3x) ──► Circuit Breaker   │
│                   │                │                │            │
│                   │                │                ▼            │
│                   │                │         ┌───────────┐       │
│                   │                │         │  CLOSED   │       │
│                   │                │         │ (normal)  │       │
│                   │                │         └─────┬─────┘       │
│                   │                │               │ 50% failures│
│                   │                │               ▼             │
│                   │                │         ┌───────────┐       │
│                   │                │         │   OPEN    │       │
│                   │                │         │ (30 sec)  │       │
│                   │                │         └─────┬─────┘       │
│                   │                │               │             │
│                   │                │               ▼             │
│                   │                │         ┌───────────┐       │
│                   ▼                ▼         │ HALF-OPEN │       │
│              Fail Fast         Exponential   │  (probe)  │       │
│                                 Backoff      └───────────┘       │
│                                                                  │
└─────────────────────────────────────────────────────────────────┘
```

**Конфигурация:**

```csharp
services.AddHttpClient<IPaymentGateway, HttpPaymentGateway>()
    .AddResilienceHandler("payment-gateway", builder =>
    {
        // Timeout: 10 секунд на запрос
        builder.AddTimeout(TimeSpan.FromSeconds(10));
        
        // Retry: 3 попытки с exponential backoff
        builder.AddRetry(new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = 3,
            Delay = TimeSpan.FromMilliseconds(500),
            BackoffType = DelayBackoffType.Exponential
        });
        
        // Circuit Breaker: открывается при 50% ошибок
        builder.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
        {
            FailureRatio = 0.5,
            SamplingDuration = TimeSpan.FromSeconds(30),
            BreakDuration = TimeSpan.FromSeconds(30)
        });
    });
```

### 5. Транзакционная согласованность

**Гарантия:** Платёж и заказ всегда обновляются атомарно.

```csharp
public async Task<Result<PaymentDto>> Handle(ConfirmPaymentCommand request, ...)
{
    await _unitOfWork.BeginTransactionAsync(cancellationToken);
    
    try
    {
        // 1. Получить и заблокировать заказ
        var order = await _ordersModule.GetOrderForPaymentAsync(orderId);
        
        // 2. Валидация бизнес-правил
        if (order.Status != "Created")
            return Fail("Order cannot be paid");
            
        if (await HasSuccessfulPayment(orderId))
            return Fail("Already paid");
        
        // 3. Вызов внешнего провайдера
        var result = await _paymentGateway.ProcessPaymentAsync(...);
        
        // 4. ATOMIC: обновление обеих сущностей
        payment.MarkAsSuccessful(result.TransactionId);
        order.MarkAsPaid();
        
        // 5. Единый коммит
        await _unitOfWork.CommitTransactionAsync();
        
        return Success(payment);
    }
    catch
    {
        await _unitOfWork.RollbackTransactionAsync();
        throw;
    }
}
```

### 6. Domain-Driven Design

**Инкапсуляция бизнес-логики в доменных сущностях:**

```csharp
public class Order : AggregateRoot<Guid>
{
    public OrderStatus Status { get; private set; }
    
    // Бизнес-правило: оплатить можно только Created заказ
    public Result MarkAsPaid(DateTime updatedAt)
    {
        if (Status != OrderStatus.Created)
            return Result.Failure(Error.Conflict(
                "Order.CannotPay", 
                $"Order cannot be paid. Current status: {Status}"));

        Status = OrderStatus.Paid;
        UpdatedAt = updatedAt;
        
        AddDomainEvent(new OrderPaidEvent(Id, UserId, Amount, Currency));
        
        return Result.Success();
    }
    
    public bool CanBePaid() => Status == OrderStatus.Created;
}
```

**Domain Events** для расширяемости:

```csharp
public record PaymentSucceededEvent(
    Guid PaymentId, 
    Guid OrderId, 
    Guid UserId, 
    decimal Amount) : DomainEvent;

// Обработчик может отправить email, webhook, аналитику и т.д.
```

---

## 🧪 Тестирование

### Unit Tests

Тестирование доменной логики в изоляции:

```csharp
public class OrderTests
{
    [Fact]
    public void MarkAsPaid_WhenCreated_ShouldSucceed()
    {
        var order = Order.Create(userId, 100, "USD", DateTime.UtcNow).Value;
        
        var result = order.MarkAsPaid(DateTime.UtcNow);
        
        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Paid);
    }
    
    [Fact]
    public void MarkAsPaid_WhenAlreadyPaid_ShouldFail()
    {
        var order = Order.Create(userId, 100, "USD", DateTime.UtcNow).Value;
        order.MarkAsPaid(DateTime.UtcNow);
        
        var result = order.MarkAsPaid(DateTime.UtcNow);
        
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Contain("CannotPay");
    }
}
```

### Integration Tests

Полный цикл с реальной базой данных (Testcontainers):

```csharp
public class PaymentEndpointsTests : IClassFixture<IntegrationTestWebAppFactory>
{
    [Fact]
    public async Task CreatePayment_WithSameIdempotencyKey_ShouldReturnSamePayment()
    {
        var client = _factory.CreateClient();
        var idempotencyKey = Guid.NewGuid().ToString();
        
        // Первый запрос
        var response1 = await client.PostAsync($"/api/orders/{orderId}/payments");
        var payment1 = await response1.Content.ReadFromJsonAsync<PaymentResponse>();
        
        // Второй запрос с тем же ключом
        var response2 = await client.PostAsync($"/api/orders/{orderId}/payments");
        var payment2 = await response2.Content.ReadFromJsonAsync<PaymentResponse>();
        
        // Должен вернуться тот же платёж
        payment1.Id.Should().Be(payment2.Id);
    }
    
    [Fact]
    public async Task ConfirmPayment_TwiceWithDifferentKeys_ShouldReturnConflict()
    {
        // Первое подтверждение — успех
        var firstConfirm = await client.PostAsync($"/api/payments/{paymentId}/confirm");
        firstConfirm.StatusCode.Should().Be(HttpStatusCode.OK);
        
        // Второе подтверждение — конфликт
        var secondConfirm = await client.PostAsync($"/api/payments/{paymentId}/confirm");
        secondConfirm.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}
```

### Запуск тестов

```bash
# Все тесты
dotnet test

# Unit тесты
dotnet test tests/OrderPaymentService.UnitTests

# Integration тесты (требует Docker)
dotnet test tests/OrderPaymentService.IntegrationTests
```

---

## 📊 Мониторинг и Health Checks

### Health Endpoint

```http
GET /health

Response: 200 OK
{
  "status": "Healthy",
  "checks": {
    "database": "Healthy",
    "redis": "Healthy"
  }
}
```

### Structured Logging (Serilog)

```json
{
  "Timestamp": "2024-01-01T10:00:00.000Z",
  "Level": "Information",
  "MessageTemplate": "Payment {PaymentId} confirmed successfully",
  "Properties": {
    "PaymentId": "550e8400-...",
    "OrderId": "660e8400-...",
    "Amount": 150.00,
    "TraceId": "00-abc123..."
  }
}
```

---

## 📁 Структура проекта

```
OrderPaymentService/
├── src/
│   ├── OrderPaymentService.Api/           # Entry point, middleware, DI
│   │   ├── Middleware/
│   │   │   └── ExceptionHandlingMiddleware.cs
│   │   ├── Behaviors/
│   │   │   └── ValidationBehavior.cs
│   │   └── Program.cs
│   │
│   ├── Modules/
│   │   ├── Identity/                       # Authentication module
│   │   │   ├── Api/
│   │   │   ├── Application/
│   │   │   ├── Domain/
│   │   │   └── Infrastructure/
│   │   │
│   │   ├── Orders/                         # Orders module
│   │   │   ├── Api/
│   │   │   ├── Application/
│   │   │   ├── Domain/
│   │   │   └── Infrastructure/
│   │   │
│   │   └── Payments/                       # Payments module
│   │       ├── Api/
│   │       ├── Application/
│   │       │   ├── Commands/
│   │       │   │   ├── CreatePayment/
│   │       │   │   └── ConfirmPayment/
│   │       │   └── Queries/
│   │       ├── Domain/
│   │       │   ├── Entities/
│   │       │   │   └── Payment.cs
│   │       │   └── Repositories/
│   │       └── Infrastructure/
│   │           └── Services/
│   │               ├── HttpPaymentGateway.cs
│   │               └── MockPaymentGateway.cs
│   │
│   └── Shared/
│       ├── Abstractions/                   # Interfaces (IUnitOfWork, etc.)
│       ├── Infrastructure/                 # Implementations
│       ├── Kernel/                         # DDD building blocks
│       │   ├── Entity.cs
│       │   ├── AggregateRoot.cs
│       │   ├── Result.cs
│       │   └── Error.cs
│       └── Migrations/                     # FluentMigrator migrations
│
├── tests/
│   ├── OrderPaymentService.UnitTests/
│   │   └── Domain/
│   │       ├── OrderTests.cs
│   │       └── PaymentTests.cs
│   │
│   └── OrderPaymentService.IntegrationTests/
│       ├── IntegrationTestWebAppFactory.cs
│       └── Endpoints/
│           ├── AuthEndpointsTests.cs
│           ├── OrderEndpointsTests.cs
│           └── PaymentEndpointsTests.cs
│
├── docker-compose.yml
└── README.md
```

---

## 🔄 Payment Flow Diagram

```
┌──────────┐      ┌──────────┐      ┌──────────┐      ┌──────────┐
│  Client  │      │   API    │      │ Database │      │ Payment  │
│          │      │          │      │          │      │ Gateway  │
└────┬─────┘      └────┬─────┘      └────┬─────┘      └────┬─────┘
     │                 │                 │                 │
     │ POST /payments  │                 │                 │
     │ Idempotency-Key │                 │                 │
     ├────────────────►│                 │                 │
     │                 │                 │                 │
     │                 │ Check Cache     │                 │
     │                 ├────────────────►│                 │
     │                 │◄────────────────┤                 │
     │                 │  (cache miss)   │                 │
     │                 │                 │                 │
     │                 │ BEGIN TX        │                 │
     │                 ├────────────────►│                 │
     │                 │                 │                 │
     │                 │ SELECT FOR UPD  │                 │
     │                 ├────────────────►│                 │
     │                 │◄────────────────┤                 │
     │                 │                 │                 │
     │                 │                 │  Process        │
     │                 ├─────────────────┼────────────────►│
     │                 │                 │                 │
     │                 │◄─────────────────────────────────┤│
     │                 │                 │  Success        │
     │                 │                 │                 │
     │                 │ UPDATE payment  │                 │
     │                 │ UPDATE order    │                 │
     │                 ├────────────────►│                 │
     │                 │                 │                 │
     │                 │ COMMIT TX       │                 │
     │                 ├────────────────►│                 │
     │                 │                 │                 │
     │                 │ Cache Result    │                 │
     │                 ├────────────────►│                 │
     │                 │                 │                 │
     │  201 Created    │                 │                 │
     │◄────────────────┤                 │                 │
     │                 │                 │                 │
```

---

## 📝 Trade-offs и решения

| Проблема | Альтернативы | Выбранное решение | Обоснование |
|----------|--------------|-------------------|-------------|
| Concurrency control | Pessimistic vs Optimistic locking | **Optimistic + RowVersion** | Меньше блокировок, лучше производительность при низком contention |
| Idempotency storage | Database vs Redis | **Redis** | Быстрее, TTL из коробки, не нагружает основную БД |
| Transaction isolation | Read Committed vs Serializable | **Serializable для платежей** | Гарантия консистентности критичнее производительности |
| External service failures | Fail fast vs Retry | **Retry + Circuit Breaker** | Устойчивость без degradation всего сервиса |
| Architecture | Microservices vs Monolith | **Modular Monolith** | Простота deployment + готовность к извлечению |

---

## 📄 License

MIT License — свободное использование и модификация.

---

## 👨‍💻 Автор

Разработано как тестовое задание для демонстрации навыков проектирования production-ready систем обработки платежей.

