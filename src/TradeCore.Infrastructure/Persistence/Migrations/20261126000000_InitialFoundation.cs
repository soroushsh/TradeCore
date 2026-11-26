using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace TradeCore.Infrastructure.Persistence.Migrations;

[DbContext(typeof(TradeCoreDbContext))]
[Migration("20261126000000_InitialFoundation")]
public sealed class InitialFoundation : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE "Users" ("Id" uuid NOT NULL PRIMARY KEY, "CreatedAtUtc" timestamp with time zone NOT NULL);
            CREATE TABLE "UserPreferences" ("UserId" uuid NOT NULL PRIMARY KEY REFERENCES "Users" ("Id") ON DELETE RESTRICT, "Language" character varying(16) NOT NULL);
            CREATE TABLE "RiskProfiles" ("Id" uuid NOT NULL PRIMARY KEY, "UserId" uuid NOT NULL REFERENCES "Users" ("Id") ON DELETE RESTRICT, "Name" character varying(100) NOT NULL, "RiskPercent" numeric(9,4) NOT NULL, "CreatedAtUtc" timestamp with time zone NOT NULL);
            CREATE UNIQUE INDEX "IX_RiskProfiles_UserId_Name" ON "RiskProfiles" ("UserId", "Name");
            """);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP TABLE "RiskProfiles";
            DROP TABLE "UserPreferences";
            DROP TABLE "Users";
            """);
    }
}
