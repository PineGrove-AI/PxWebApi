using PCAxis.Menu.Implementations;

namespace PxWeb.UnitTests.DataSource
{
    [TestClass]
    [DoNotParallelize]
    public class PostgresDatamodelMenuTest
    {
        [TestCleanup]
        public void Cleanup()
        {
            ConfigDatamodelMenu.OverrideDatamodelMenuType = null;
        }

        [TestMethod]
        [DataRow("Postgres")]
        [DataRow("POSTGRES")]
        public void UseIfPostgres_WithPostgres_SetsMenuType(string dataProvider)
        {
            PostgresDatamodelMenu.UseIfPostgres(dataProvider);

            Assert.AreEqual(typeof(PostgresDatamodelMenu), ConfigDatamodelMenu.OverrideDatamodelMenuType);
        }

        [TestMethod]
        [DataRow("Sql")]
        [DataRow("Oracle")]
        public void UseIfPostgres_WithOtherProviders_DoesNothing(string dataProvider)
        {
            PostgresDatamodelMenu.UseIfPostgres(dataProvider);

            Assert.IsNull(ConfigDatamodelMenu.OverrideDatamodelMenuType);
        }

        [TestMethod]
        public void UseIfPostgres_WhenTypeIsAlreadySet_KeepsIt()
        {
            ConfigDatamodelMenu.OverrideDatamodelMenuType = typeof(MsSqlDatamodelMenu);

            PostgresDatamodelMenu.UseIfPostgres("Postgres");

            Assert.AreEqual(typeof(MsSqlDatamodelMenu), ConfigDatamodelMenu.OverrideDatamodelMenuType);
        }

        [TestMethod]
        public void ToPostgresSql_MakesOnlyTheFirstWithRecursive()
        {
            var sql = "\n  WITH base as (select 1), PxMenuCTE1 as (select 2) select * from base /* with */";

            var result = PostgresDatamodelMenu.ToPostgresSql(sql);

            Assert.AreEqual("with recursive base as (select 1), PxMenuCTE1 as (select 2) select * from base /* with */", result);
        }
    }
}
