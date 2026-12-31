using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Hud;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Prüft die Regeln der Meldungen: eine zur Zeit, höchstens drei, Wichtiges zuerst.</summary>
    public sealed class ToastQueueTests
    {
        private ToastQueue _toasts;

        [SetUp]
        public void SetUp()
        {
            _toasts = new ToastQueue(TestContent.Db.Tuning.Feedback);
        }

        [Test]
        public void OneAtATimeInOrder()
        {
            _toasts.Show("eins", 1);
            _toasts.Show("zwei", 1);
            _toasts.Update(0.01f, false);
            Assert.That(_toasts.Current, Is.EqualTo("eins"));
            _toasts.Update(_toasts.SecondsLeft + 0.01f, false);
            Assert.That(_toasts.Current, Is.EqualTo("zwei"));
        }

        [Test]
        public void NeverMoreThanThreeAndTheOldestLeastImportantGoes()
        {
            _toasts.Show("alt", 0);
            _toasts.Show("wichtig", 2);
            _toasts.Show("neu", 0);
            _toasts.Show("noch neuer", 0);
            Assert.That(_toasts.Count, Is.EqualTo(ToastQueue.Capacity));
            string seen = "";
            for (int i = 0; i < 4; i++)
            {
                _toasts.Update(100f, false);
                seen += _toasts.Current + ";";
            }

            Assert.That(seen, Is.EqualTo("wichtig;neu;noch neuer;;"));
        }

        [Test]
        public void SameTextCountsOnce()
        {
            _toasts.Show("gleich", 1);
            _toasts.Show("gleich", 1);
            _toasts.Update(0.01f, false);
            _toasts.Show("gleich", 1);
            Assert.That(_toasts.Count, Is.EqualTo(1));
        }

        [Test]
        public void UrgentMessageStepsInAndTheOtherReturns()
        {
            _toasts.Show("normal", 1);
            _toasts.Update(0.01f, false);
            _toasts.Show("Boss", ToastQueue.MaxImportance);
            Assert.That(_toasts.Current, Is.EqualTo("Boss"));
            _toasts.Update(_toasts.SecondsLeft + 0.01f, false);
            Assert.That(_toasts.Current, Is.EqualTo("normal"));
        }

        [Test]
        public void NothingAppearsOrAgesWhileHeld()
        {
            _toasts.Show("später", 1);
            _toasts.Update(50f, true);
            Assert.That(_toasts.Current, Is.Null);
            _toasts.Update(0.01f, false);
            Assert.That(_toasts.Current, Is.EqualTo("später"));
        }
    }
}
