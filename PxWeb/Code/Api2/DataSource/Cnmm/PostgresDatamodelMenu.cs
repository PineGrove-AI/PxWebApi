using System.Data;
using System.Text.RegularExpressions;

using Npgsql;

using PCAxis.Menu;
using PCAxis.Menu.Implementations;

namespace PxWeb.Code.Api2.DataSource.Cnmm
{
    /// <summary>
    /// DatamodelMenu for PostgreSQL. ConfigDatamodelMenu has one for SQL Server and one for Oracle.
    /// </summary>
    public class PostgresDatamodelMenu : DatamodelMenu
    {
        private string _connectionString = "";

        /// <summary>
        /// The signature ConfigDatamodelMenu requires of an OverrideDatamodelMenuType.
        /// </summary>
        public PostgresDatamodelMenu(string connectionString, string language, DatamodelMenuInitialization? initializationFunction)
            : base('@', language, m =>
            {
                ((PostgresDatamodelMenu)m)._connectionString = connectionString;
                m.AddSqlHints(SqlHint.UseRecursiveCTE);
                initializationFunction?.Invoke(m);
            })
        { }

        /// <summary>
        /// Makes ConfigDatamodelMenu use this class if the data provider in SqlDb.config is Postgres.
        /// A type that has already been chosen, for example in app.config, is kept.
        /// </summary>
        public static void UseIfPostgres(string dataProvider)
        {
            if (string.Equals(dataProvider, "Postgres", StringComparison.OrdinalIgnoreCase))
            {
                ConfigDatamodelMenu.OverrideDatamodelMenuType ??= typeof(PostgresDatamodelMenu);
            }
        }

        /// <summary>
        /// The menu's SQL has recursive common table expressions. PostgreSQL only allows them
        /// after WITH RECURSIVE, which SQL Server does not have.
        /// </summary>
        public static string ToPostgresSql(string sql)
        {
            return Regex.Replace(sql, @"^\s*with\s", "with recursive ", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
        }

        public override DataTable GetDataTableBySelection(string menu, string selection, int numberOfLevels, string sql, DatabaseParameterCollection parameters)
        {
            var dataTable = new DataTable();

            using var connection = new NpgsqlConnection(_connectionString);
            connection.Open();

            using var command = new NpgsqlCommand(ToPostgresSql(sql), connection);
            command.Parameters.AddWithValue("menu", menu);
            command.Parameters.AddWithValue("selection", selection);
            command.Parameters.AddWithValue("levels", numberOfLevels);

            using var adapter = new NpgsqlDataAdapter(command);
            adapter.Fill(dataTable);

            return dataTable;
        }
    }
}
