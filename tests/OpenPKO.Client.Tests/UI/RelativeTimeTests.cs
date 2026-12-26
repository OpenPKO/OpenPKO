using System;
using NUnit.Framework;
using OpenPKO.Client.UI;

namespace OpenPKO.Client.Tests.UI
{
    public class RelativeTimeTests
    {
        private static readonly DateTime Now = new DateTime(2026, 9, 25, 12, 0, 0, DateTimeKind.Local);

        [TestCase(0, "time.today")]
        [TestCase(1, "time.yesterday")]
        [TestCase(7, "time.last-week")]
        [TestCase(13, "time.last-week")]
        [TestCase(30, "time.last-month")]
        [TestCase(59, "time.last-month")]
        public void A_time_some_days_back_reads_as_its_key(int days, string key)
        {
            var text = RelativeTime.Describe(Now.AddDays(-days), Now);

            Assert.That(text.Key, Is.EqualTo(key));
            Assert.That(text.Arguments, Is.Null);
        }

        [TestCase(2, "time.days-ago", 2)]
        [TestCase(6, "time.days-ago", 6)]
        [TestCase(14, "time.weeks-ago", 2)]
        [TestCase(20, "time.weeks-ago", 2)]
        [TestCase(21, "time.weeks-ago", 3)]
        [TestCase(29, "time.weeks-ago", 4)]
        [TestCase(60, "time.months-ago", 2)]
        [TestCase(89, "time.months-ago", 2)]
        [TestCase(90, "time.months-ago", 3)]
        [TestCase(400, "time.months-ago", 13)]
        public void A_time_some_days_back_reads_as_its_key_with_a_count(int days, string key, int count)
        {
            var text = RelativeTime.Describe(Now.AddDays(-days), Now);

            Assert.That(text.Key, Is.EqualTo(key));
            Assert.That(text.Arguments?["count"], Is.EqualTo(count));
        }

        [Test]
        public void A_utc_time_counts_its_days_in_local_time()
        {
            var text = RelativeTime.Describe(Now.AddDays(-2).ToUniversalTime(), Now);

            Assert.That(text.Key, Is.EqualTo("time.days-ago"));
            Assert.That(text.Arguments?["count"], Is.EqualTo(2));
        }

        [Test]
        public void A_time_early_in_the_day_is_today_late_in_the_same_day()
        {
            DateTime lateNow = Now.Date.AddHours(23).AddMinutes(59);

            Assert.That(RelativeTime.Describe(Now.Date.AddMinutes(1), lateNow).Key, Is.EqualTo("time.today"));
        }

        [Test]
        public void A_time_late_in_the_day_before_is_yesterday_early_in_the_next_day()
        {
            DateTime earlyNow = Now.Date.AddMinutes(1);

            Assert.That(RelativeTime.Describe(Now.Date.AddMinutes(-1), earlyNow).Key, Is.EqualTo("time.yesterday"));
        }

        [Test]
        public void A_time_after_now_reads_as_today()
        {
            Assert.That(RelativeTime.Describe(Now.AddDays(3), Now).Key, Is.EqualTo("time.today"));
        }
    }
}
