using Escape.Flow;
using NUnit.Framework;

namespace Escape.Tests
{
    public class SceneReloaderTests
    {
        [SetUp]
        public void SetUp()
        {
            SceneReloader.ClearPendingShutterOpen();
        }

        [TearDown]
        public void TearDown()
        {
            SceneReloader.ClearPendingShutterOpen();
        }

        [Test]
        public void PendingShutterOpen_MarkConsumeAndClearBehaveDeterministically()
        {
            Assert.IsFalse(SceneReloader.ConsumePendingShutterOpen());

            SceneReloader.MarkPendingShutterOpen();
            Assert.IsTrue(SceneReloader.ConsumePendingShutterOpen());
            Assert.IsFalse(SceneReloader.ConsumePendingShutterOpen());

            SceneReloader.MarkPendingShutterOpen();
            SceneReloader.ClearPendingShutterOpen();
            Assert.IsFalse(SceneReloader.ConsumePendingShutterOpen());
        }
    }
}
