using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Tests.Common;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    public class UnitTestsBase
    {
        protected TestDb testDb;
        protected ApplicationDbContext dbContext;

        [SetUp]
        public async Task SetUpBase()
        {
            this.testDb = new TestDb();
            this.dbContext = this.testDb.CreateDbContext();
            await this.testDb.SeedDatabaseAsync(this.dbContext);
        }

        [TearDown]
        public async Task TearDownBase()
        {
            await this.dbContext.DisposeAsync();
        }
    }
}
