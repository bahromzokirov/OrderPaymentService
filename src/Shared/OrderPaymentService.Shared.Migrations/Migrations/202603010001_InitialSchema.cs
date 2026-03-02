using FluentMigrator;

namespace OrderPaymentService.Shared.Migrations.Migrations;

/// <summary>
/// Initial database schema creation.
/// Creates all schemas, tables, indexes, and constraints for the modular monolith.
/// </summary>
[Migration(202603010001)]
public class InitialSchema : Migration
{
    public override void Up()
    {
        // Create schemas
        Create.Schema("identity");
        Create.Schema("orders");
        Create.Schema("payments");

        // ========== IDENTITY MODULE ==========
        Create.Table("users").InSchema("identity")
            .WithColumn("id").AsGuid().PrimaryKey()
            .WithColumn("email").AsString(255).NotNullable().Unique()
            .WithColumn("password_hash").AsString(255).NotNullable()
            .WithColumn("created_at").AsDateTimeOffset().NotNullable().WithDefault(SystemMethods.CurrentUTCDateTime)
            .WithColumn("last_login_at").AsDateTimeOffset().Nullable();

        Create.Index("idx_users_email")
            .OnTable("users").InSchema("identity")
            .OnColumn("email");

        // ========== ORDERS MODULE ==========
        Create.Table("orders").InSchema("orders")
            .WithColumn("id").AsGuid().PrimaryKey()
            .WithColumn("user_id").AsGuid().NotNullable()
            .WithColumn("amount").AsDecimal(18, 2).NotNullable()
            .WithColumn("currency").AsString(3).NotNullable()
            .WithColumn("status").AsString(20).NotNullable().WithDefaultValue("Created")
            .WithColumn("created_at").AsDateTimeOffset().NotNullable().WithDefault(SystemMethods.CurrentUTCDateTime)
            .WithColumn("updated_at").AsDateTimeOffset().Nullable();

        Create.Index("idx_orders_user_id")
            .OnTable("orders").InSchema("orders")
            .OnColumn("user_id");

        Create.Index("idx_orders_status")
            .OnTable("orders").InSchema("orders")
            .OnColumn("status");

        // ========== PAYMENTS MODULE ==========
        Create.Table("payments").InSchema("payments")
            .WithColumn("id").AsGuid().PrimaryKey()
            .WithColumn("order_id").AsGuid().NotNullable()
            .WithColumn("user_id").AsGuid().NotNullable()
            .WithColumn("amount").AsDecimal(18, 2).NotNullable()
            .WithColumn("status").AsString(20).NotNullable().WithDefaultValue("Pending")
            .WithColumn("idempotency_key").AsString(255).Nullable()
            .WithColumn("external_transaction_id").AsString(255).Nullable()
            .WithColumn("failure_reason").AsString(500).Nullable()
            .WithColumn("created_at").AsDateTimeOffset().NotNullable().WithDefault(SystemMethods.CurrentUTCDateTime)
            .WithColumn("processed_at").AsDateTimeOffset().Nullable();

        Create.Index("idx_payments_order_id")
            .OnTable("payments").InSchema("payments")
            .OnColumn("order_id");

        Create.Index("idx_payments_user_id")
            .OnTable("payments").InSchema("payments")
            .OnColumn("user_id");

        // Partial unique index for idempotency_key (only for non-NULL values)
        Execute.Sql(@"
            CREATE UNIQUE INDEX idx_payments_idempotency_key 
            ON payments.payments(idempotency_key) 
            WHERE idempotency_key IS NOT NULL;
        ");

        // ========== SHARED TABLES ==========
        Create.Table("idempotency_keys").InSchema("public")
            .WithColumn("key").AsString(255).PrimaryKey()
            .WithColumn("response").AsCustom("JSONB").NotNullable()
            .WithColumn("created_at").AsDateTimeOffset().NotNullable().WithDefault(SystemMethods.CurrentUTCDateTime)
            .WithColumn("expires_at").AsDateTimeOffset().NotNullable();

        Create.Index("idx_idempotency_keys_expires_at")
            .OnTable("idempotency_keys").InSchema("public")
            .OnColumn("expires_at");
    }

    public override void Down()
    {
        // Drop tables in reverse order
        Delete.Table("idempotency_keys").InSchema("public");
        Delete.Table("payments").InSchema("payments");
        Delete.Table("orders").InSchema("orders");
        Delete.Table("users").InSchema("identity");

        // Drop schemas
        Delete.Schema("payments");
        Delete.Schema("orders");
        Delete.Schema("identity");
    }
}
