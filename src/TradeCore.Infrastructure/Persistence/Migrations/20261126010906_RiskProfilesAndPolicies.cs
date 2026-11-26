using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradeCore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RiskProfilesAndPolicies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ExcessLeverage",
                table: "SignalExecutionPolicies",
                type: "character varying(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "REJECT");

            migrationBuilder.AddColumn<string>(
                name: "ExcessRisk",
                table: "SignalExecutionPolicies",
                type: "character varying(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "REJECT");

            migrationBuilder.AddColumn<string>(
                name: "MissingLeverage",
                table: "SignalExecutionPolicies",
                type: "character varying(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "USER_SETTINGS");

            migrationBuilder.AddColumn<string>(
                name: "MissingRisk",
                table: "SignalExecutionPolicies",
                type: "character varying(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "USER_SETTINGS");

            migrationBuilder.AddColumn<decimal>(
                name: "FixedRiskUsdt",
                table: "RiskProfiles",
                type: "numeric(28,10)",
                precision: 28,
                scale: 10,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Leverage",
                table: "RiskProfiles",
                type: "numeric(28,10)",
                precision: 28,
                scale: 10,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "MaxDailyLoss",
                table: "RiskProfiles",
                type: "numeric(28,10)",
                precision: 28,
                scale: 10,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "MaxExposure",
                table: "RiskProfiles",
                type: "numeric(28,10)",
                precision: 28,
                scale: 10,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "MaxLeverage",
                table: "RiskProfiles",
                type: "numeric(28,10)",
                precision: 28,
                scale: 10,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "MaxOpenRisk",
                table: "RiskProfiles",
                type: "numeric(28,10)",
                precision: 28,
                scale: 10,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "MaxPositionNotional",
                table: "RiskProfiles",
                type: "numeric(28,10)",
                precision: 28,
                scale: 10,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "MaxPositions",
                table: "RiskProfiles",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "MaxRiskPercent",
                table: "RiskProfiles",
                type: "numeric(28,10)",
                precision: 28,
                scale: 10,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "MaxRiskUsdt",
                table: "RiskProfiles",
                type: "numeric(28,10)",
                precision: 28,
                scale: 10,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "MinAvailableMargin",
                table: "RiskProfiles",
                type: "numeric(28,10)",
                precision: 28,
                scale: 10,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "Mode",
                table: "RiskProfiles",
                type: "character varying(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExcessLeverage",
                table: "SignalExecutionPolicies");

            migrationBuilder.DropColumn(
                name: "ExcessRisk",
                table: "SignalExecutionPolicies");

            migrationBuilder.DropColumn(
                name: "MissingLeverage",
                table: "SignalExecutionPolicies");

            migrationBuilder.DropColumn(
                name: "MissingRisk",
                table: "SignalExecutionPolicies");

            migrationBuilder.DropColumn(
                name: "FixedRiskUsdt",
                table: "RiskProfiles");

            migrationBuilder.DropColumn(
                name: "Leverage",
                table: "RiskProfiles");

            migrationBuilder.DropColumn(
                name: "MaxDailyLoss",
                table: "RiskProfiles");

            migrationBuilder.DropColumn(
                name: "MaxExposure",
                table: "RiskProfiles");

            migrationBuilder.DropColumn(
                name: "MaxLeverage",
                table: "RiskProfiles");

            migrationBuilder.DropColumn(
                name: "MaxOpenRisk",
                table: "RiskProfiles");

            migrationBuilder.DropColumn(
                name: "MaxPositionNotional",
                table: "RiskProfiles");

            migrationBuilder.DropColumn(
                name: "MaxPositions",
                table: "RiskProfiles");

            migrationBuilder.DropColumn(
                name: "MaxRiskPercent",
                table: "RiskProfiles");

            migrationBuilder.DropColumn(
                name: "MaxRiskUsdt",
                table: "RiskProfiles");

            migrationBuilder.DropColumn(
                name: "MinAvailableMargin",
                table: "RiskProfiles");

            migrationBuilder.DropColumn(
                name: "Mode",
                table: "RiskProfiles");
        }
    }
}

