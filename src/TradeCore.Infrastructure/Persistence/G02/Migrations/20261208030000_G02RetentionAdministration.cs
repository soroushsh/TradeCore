using Microsoft.EntityFrameworkCore.Migrations;

namespace TradeCore.Infrastructure.Persistence.G02.Migrations;

// Controlled isolated protocol CHECK/function/trigger/ACL installation. Existing
// rows, entity layout and all five preceding migration artifacts remain unchanged.
public partial class G02RetentionAdministration : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)=>migrationBuilder.Sql(G02RetentionAdministrationSql.Install);
    protected override void Down(MigrationBuilder migrationBuilder)
        =>throw new NotSupportedException("Retained original decisions and attempts require a separately reviewed forward migration.");
}
