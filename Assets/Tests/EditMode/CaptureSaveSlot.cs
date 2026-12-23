using Caravans.FrontDoor;
using NUnit.Framework;

namespace Caravans.Play.Tests
{
    [SetUpFixture]
    public class CaptureSaveSlot
    {
        string previous;

        [OneTimeSetUp]
        public void SetUp()
        {
            previous = SaveSlot.FileNameOverride;
            SaveSlot.FileNameOverride = SaveSlot.CaptureFileName;
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            SaveSlot.FileNameOverride = previous;
        }
    }
}
