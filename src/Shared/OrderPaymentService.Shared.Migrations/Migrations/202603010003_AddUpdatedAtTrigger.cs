using FluentMigrator;

namespace OrderPaymentService.Shared.Migrations.Migrations;

/// <summary>
/// Adds automatic updated_at timestamp trigger for orders table.
/// This trigger automatically sets updated_at to current timestamp on every UPDATE.
/// </summary>
[Migration(202603010003)]
public class AddUpdatedAtTrigger : Migration
{
    public override void Up()
    {
        // Create trigger function
        Execute.Sql(@"
            CREATE OR REPLACE FUNCTION update_updated_at_column()
            RETURNS TRIGGER AS $$
            BEGIN
                NEW.updated_at = NOW();
                RETURN NEW;
            END;
            $$ LANGUAGE plpgsql;
        ");

        // Create trigger on orders table
        Execute.Sql(@"
            CREATE TRIGGER set_updated_at
            BEFORE UPDATE ON orders.orders
            FOR EACH ROW
            EXECUTE FUNCTION update_updated_at_column();
        ");
    }

    public override void Down()
    {
        Execute.Sql("DROP TRIGGER IF EXISTS set_updated_at ON orders.orders;");
        Execute.Sql("DROP FUNCTION IF EXISTS update_updated_at_column();");
    }
}

