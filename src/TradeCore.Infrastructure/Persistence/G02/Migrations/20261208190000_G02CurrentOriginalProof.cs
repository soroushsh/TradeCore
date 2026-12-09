using Microsoft.EntityFrameworkCore.Migrations;

namespace TradeCore.Infrastructure.Persistence.G02.Migrations;

public partial class G02CurrentOriginalProof : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)=>migrationBuilder.Sql(G02CurrentOriginalProofMigrationSql.Install);
    protected override void Down(MigrationBuilder migrationBuilder)
        =>throw new NotSupportedException("Current original-proof safety requires a separately reviewed forward revision.");
}
