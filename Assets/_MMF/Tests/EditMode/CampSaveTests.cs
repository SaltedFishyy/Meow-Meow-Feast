using System.IO;
using System.Text.RegularExpressions;
using MMF.Camp;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MMF.Tests
{
    public sealed class CampSaveTests
    {
        private string _path;

        [SetUp]
        public void SetUp() => _path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        [TearDown]
        public void TearDown()
        {
            File.Delete(_path);
            File.Delete(_path + ".tmp");
        }

        [Test]
        public void SaveAndReplaceRoundTripCoins()
        {
            CampSaveStore.Save(new CampSave { Coins = 8 }, _path);
            Assert.AreEqual(8, CampSaveStore.Load(_path).Coins);
            CampSaveStore.Save(new CampSave { Coins = 19 }, _path);
            Assert.AreEqual(19, CampSaveStore.Load(_path).Coins);
            Assert.IsFalse(File.Exists(_path + ".tmp"));
        }

        [Test]
        public void MissingFileStartsEmpty()
        {
            Assert.AreEqual(0, CampSaveStore.Load(_path).Coins);
        }

        [TestCase("broken json")]
        [TestCase("")]
        public void CorruptFileWarnsAndStartsEmpty(string contents)
        {
            File.WriteAllText(_path, contents);
            LogAssert.Expect(LogType.Warning, new Regex("^Cannot read camp save"));
            Assert.AreEqual(0, CampSaveStore.Load(_path).Coins);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
