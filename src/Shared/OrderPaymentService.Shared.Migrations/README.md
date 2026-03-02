# Database Migrations

This project contains database migrations for OrderPaymentService using FluentMigrator.

## Migrations Overview

### 202603010001_InitialSchema
- Creates schemas: `identity`, `orders`, `payments`
- Creates all core tables with proper structure:
  - **identity.users**: id, email, password_hash, created_at, last_login_at, version
  - **orders.orders**: id, user_id, amount, currency, status, created_at, updated_at, row_version, version
  - **payments.payments**: id, order_id, user_id, amount, status, idempotency_key, external_transaction_id, failure_reason, created_at, processed_at, version
  - **public.idempotency_keys**: key, response (JSONB), created_at, expires_at
- Creates all necessary indexes including partial unique index on idempotency_key
- ✅ All aggregate roots include `version` column for optimistic concurrency from the start
- ✅ Proper data types (TIMESTAMPTZ via DateTimeOffset, DECIMAL(18,2), etc.)

### 202603010002_AddIdempotencyCleanupFunction
- Adds PostgreSQL function `cleanup_expired_idempotency_keys()`
- Returns count of deleted records
- Should be called periodically by application to prevent table bloat

### 202603010003_AddUpdatedAtTrigger
- Adds automatic `updated_at` timestamp trigger for orders.orders table
- Automatically sets updated_at to current timestamp on every UPDATE operation
- Eliminates need to manually set updated_at in application code

## Running Migrations

Migrations are automatically applied on application startup via `Program.cs`.

### Manual Migration Commands

```bash
# Apply all pending migrations
dotnet run --project src/OrderPaymentService.Api -- migrate

# Rollback to specific version
dotnet run --project src/OrderPaymentService.Api -- rollback --version 202603010001

# Rollback all migrations
dotnet run --project src/OrderPaymentService.Api -- rollback --version 0
```

## Creating New Migration

1. Create new class in `Migrations` folder:

```csharp
using FluentMigrator;

namespace OrderPaymentService.Shared.Migrations.Migrations;

[Migration(202603010003)] // YYYYMMDDnnnn format
public class AddPaymentMethodColumn : Migration
{
    public override void Up()
    {
        Alter.Table("payments")
            .InSchema("payments")
            .AddColumn("payment_method").AsString(50).Nullable();
    }

    public override void Down()
    {
        Delete.Column("payment_method")
            .FromTable("payments")
            .InSchema("payments");
    }
}
```

2. Restart application or run migration command

## Key Design Decisions

### 1. Partial Unique Index for Payment Safety
```sql
CREATE UNIQUE INDEX idx_payments_one_successful_per_order 
    ON payments.payments(order_id) WHERE status = 'Successful';
```
This is a **safety net at database level** - even if application logic has bugs, PostgreSQL will prevent double successful payment for the same order.

### 2. Row Versioning for Optimistic Concurrency
The `row_version` column is automatically incremented on every update via trigger, enabling optimistic concurrency control in application code.

### 3. Idempotency Keys with Expiration
HTTP idempotency keys are stored for 24 hours and then cleaned up to prevent table bloat.

### 4. Audit Log
All critical operations (order status changes, payment confirmations) should be logged to `audit_log` table for compliance and debugging.

## Schema Structure

```
identity
├── users (id, email, password_hash)

orders
├── orders (id, user_id, amount, currency, status, row_version)

payments
├── payments (id, order_id, user_id, amount, status, idempotency_key)

public
├── idempotency_keys (key, user_id, response, expires_at)
└── audit_log (id, entity_type, entity_id, action, old_value, new_value)
```

## Migration Strategy

- ✅ **Idempotent**: Safe to run multiple times
- ✅ **Transactional**: Each migration runs in a transaction
- ✅ **Versioned**: Sequential version numbers in YYYYMMDDnnnn format
- ✅ **Reversible**: Every migration has Up() and Down() methods
- ✅ **Validated**: FluentMigrator validates migrations before execution
