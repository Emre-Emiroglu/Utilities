using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using Utilities.Runtime;

namespace Utilities.Tests.EditMode.Tests
{
    public sealed class UtilitiesEditModeTests
    {
        private CultureInfo _previousCulture;

        [SetUp]
        public void SetUp()
        {
            // FormatNumber uses the current culture's decimal separator ("1,5M" on e.g. tr-TR or de-DE machines).
            _previousCulture = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        }

        [TearDown]
        public void TearDown() => CultureInfo.CurrentCulture = _previousCulture;

        [Test]
        public void FormatNumber_ShouldReturnFormattedString()
        {
            Assert.AreEqual("1.5M", TextFormatter.FormatNumber(1500000));
            Assert.AreEqual("1.5k", TextFormatter.FormatNumber(1500));
            Assert.AreEqual("123", TextFormatter.FormatNumber(123));
        }
        
        [Test]
        public void FormatTime_ShouldReturnCorrectFormat()
        {
            string result = TextFormatter.FormatTime(3661);
            
            Assert.AreEqual("00:01:01:01", result);
        }
        
        [Test]
        public void FormatNumber_ShouldUseThresholdsAndDecimals()
        {
            Assert.AreEqual("999", TextFormatter.FormatNumber(999));
            Assert.AreEqual("1k", TextFormatter.FormatNumber(1000));
            Assert.AreEqual("12.34k", TextFormatter.FormatNumber(12340));
            Assert.AreEqual("123.4k", TextFormatter.FormatNumber(123400));
            Assert.AreEqual("1.23M", TextFormatter.FormatNumber(1230000));
            Assert.AreEqual("123.4M", TextFormatter.FormatNumber(123400000));
            Assert.AreEqual("2.1B", TextFormatter.FormatNumber(int.MaxValue));
            Assert.AreEqual("-1500", TextFormatter.FormatNumber(-1500));
        }

        [Test]
        public void FormatTime_LargestShownUnitCarriesTheWholeDuration()
        {
            Assert.AreEqual("01:01:01", TextFormatter.FormatTime(3661, TimeFormattingTypes.HoursMinutesSeconds));
            Assert.AreEqual("61:01", TextFormatter.FormatTime(3661, TimeFormattingTypes.MinutesSeconds));
            Assert.AreEqual("75", TextFormatter.FormatTime(75, TimeFormattingTypes.Seconds));
            Assert.AreEqual("26:00:00", TextFormatter.FormatTime(93600, TimeFormattingTypes.HoursMinutesSeconds));
        }

        [Test]
        public void FormatTime_WithMilliSeconds_AppendsHundredths()
        {
            Assert.AreEqual("01:05:50", TextFormatter.FormatTime(65.5, TimeFormattingTypes.MinutesSeconds, true));
        }

        [Test]
        public void Shuffle_ShouldChangeOrder()
        {
            List<int> original = new List<int> { 1, 2, 3, 4, 5 };
            List<int> shuffled = RuntimeUtilities.Shuffle(new List<int>(original));

            CollectionAssert.AreEquivalent(original, shuffled);
            Assert.AreNotEqual(original, shuffled);
        }

        [Test]
        public void Shuffle_ShufflesInPlaceAndReturnsTheSameList()
        {
            List<int> list = new List<int> { 1, 2, 3, 4, 5 };

            List<int> result = RuntimeUtilities.Shuffle(list);

            Assert.AreSame(list, result);
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4, 5 }, list);
        }
        
        [Test]
        public void BubbleSort_ShouldSortListCorrectly()
        {
            var unsorted = new List<int> { 5, 2, 4, 1, 3 };
            var expected = new List<int> { 1, 2, 3, 4, 5 };

            var result = RuntimeUtilities.BubbleSort(new List<int>(unsorted));

            CollectionAssert.AreEqual(expected, result);
        }

        [Test]
        public void BubbleSort_SortsArraysInPlace()
        {
            int[] scores = { 30, 10, 20 };

            RuntimeUtilities.BubbleSort(scores);

            CollectionAssert.AreEqual(new[] { 10, 20, 30 }, scores);
        }
    }
}