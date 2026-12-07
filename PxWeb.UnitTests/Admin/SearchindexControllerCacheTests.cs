using System;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Options;

using Px.Abstractions;

using PxWeb.Code.BackgroundWorker;
using PxWeb.Controllers.Api2.Admin;

namespace PxWeb.UnitTests.Admin
{
    /// <summary>
    /// A table has been added to the database after the list of tables was cached.
    /// Uses the real cache and lookup of tables. The database and the index are mocks.
    /// </summary>
    [TestClass]
    public class SearchindexControllerCacheTests
    {
        private readonly BackgroundWorkerQueue _queue = new();
        private readonly Mock<IIndex> _index = new();
        private SearchindexController _controller = null!;

        [TestInitialize]
        public void Initialize()
        {
            var tables = new Dictionary<string, ItemSelection> { ["OLD"] = new("AA", "OLD") };
            var menu = new Mock<IItemSelectionResolverFactory>();
            menu.Setup(m => m.GetMenuLookupTables("en")).Returns(() => new(tables));

            var configuration = new PxApiConfigurationOptions { Languages = [new PxWeb.Config.Api2.Language { Id = "en", Label = "English" }] };
            var configurationService = new Mock<IPxApiConfigurationService>();
            configurationService.Setup(c => c.GetConfiguration()).Returns(configuration);

            var cache = new PxCache(new Mock<ILogger<PxCache>>().Object);
            var resolver = new ItemSelectionResolverCnmm(cache, menu.Object, configurationService.Object, Options.Create(new CnmmConfigurationOptions()));

            // Caches the list of tables. The new table is added afterwards.
            resolver.ResolveTable("en", "OLD", out _);
            tables["NEW"] = new("AA", "NEW");

            var root = new PxMenuItem(null, "", "", "A", "", "root", "");
            root.SubItems.Add(CreateTableLink());
            var builder = new Mock<IPXModelBuilder>();
            builder.Setup(b => b.Model).Returns(ModelStore.CreateModelA());

            var dataSource = new Mock<IDataSource>();
            dataSource.Setup(d => d.LoadDatabaseStructure("en")).Returns(root);
            dataSource.Setup(d => d.GetTablesPublishedBetween(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns(["NEW"]);
            dataSource.Setup(d => d.GetTableLanguages()).Returns([]);
            dataSource.Setup(d => d.CreateMenuTableLink("NEW", "en")).Returns(() => Exists() ? CreateTableLink() : null);
            dataSource.Setup(d => d.CreateBuilder("NEW", "en")).Returns(() => Exists() ? builder.Object : null);

            bool Exists()
            {
                resolver.ResolveTable("en", "NEW", out var exists);
                return exists;
            }

            var backend = new Mock<ISearchBackend>();
            backend.Setup(b => b.GetIndex()).Returns(_index.Object);
            var stateProvider = new Mock<IControllerStateProvider>();
            stateProvider.Setup(s => s.Load(It.IsAny<string>())).Returns(new Mock<IControllerState>().Object);

            _controller = new SearchindexController(_queue, stateProvider.Object, dataSource.Object, backend.Object,
                configurationService.Object, new Mock<ILogger<SearchindexController>>().Object, cache);
        }

        [TestMethod]
        public async Task IndexDatabase_WithCachedTableList_IndexesNewTable()
        {
            _controller.IndexDatabase(pastHours: null);
            await RunQueuedJob();

            _index.Verify(i => i.AddEntry(It.Is<TableInformation>(t => t.Id == "NEW"), It.IsAny<PXMeta>()), Times.Once);
        }

        [TestMethod]
        public async Task IndexDatabase_PastHoursWithCachedTableList_UpdatesNewTable()
        {
            _controller.IndexDatabase(pastHours: 1);
            await RunQueuedJob();

            VerifyNewTableUpdated();
        }

        [TestMethod]
        public async Task IndexDatabase_TablesWithCachedTableList_UpdatesNewTable()
        {
            _controller.IndexDatabase(["NEW"]);
            await RunQueuedJob();

            VerifyNewTableUpdated();
        }

        private void VerifyNewTableUpdated()
        {
            _index.Verify(i => i.RemoveEntry("NEW"), Times.Never);
            _index.Verify(i => i.UpdateEntry(It.Is<TableInformation>(t => t.Id == "NEW"), It.IsAny<PXMeta>()), Times.Once);
        }

        private async Task RunQueuedJob()
        {
            var job = await _queue.DequeueAsync(CancellationToken.None);
            await job(CancellationToken.None);
        }

        private static TableLink CreateTableLink()
        {
            return new TableLink("New table", "New table", "AA", "AA", "NEW", "", LinkType.Table, TableStatus.AccessibleToAll,
                DateTime.Now, DateTime.Now, "2000", "2005", "NEW", PresCategory.Official);
        }
    }
}
