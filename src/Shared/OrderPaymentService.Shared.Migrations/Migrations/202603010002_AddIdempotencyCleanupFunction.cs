using FluentMigrator;

namespace OrderPaymentService.Shared.Migrations.Migrations;

/// <summary>
/// Adds a cleanup function for expired idempotency keys.
/// This function should be called periodically by the application to prevent table bloat.
/// </summary>
[Migration(202603010002)]
public class AddIdempotencyCleanupFunction : Migration
{
    public override void Up()
    {
        Execute.Sql(@"
            CREATE OR REPLACE FUNCTION cleanup_expired_idempotency_keys()
            RETURNS INTEGER AS $$
            DECLARE
                deleted_count INTEGER;
            BEGIN
                DELETE FROM public.idempotency_keys
                WHERE expires_at < NOW();
                
                GET DIAGNOSTICS deleted_count = ROW_COUNT;
                
                RETURN deleted_count;
            END;
            $$ LANGUAGE plpgsql;
        ");
    }

    public override void Down()
    {
        Execute.Sql("DROP FUNCTION IF EXISTS cleanup_expired_idempotency_keys();");
    }
}

