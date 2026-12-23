namespace Jar.Tests
{
    using Jar.ViewModel;
    using Jar.Core;
    using NUnit.Framework;

    public class MainViewModelTests
    {
        [Test]
        public void DefaultsEnableBuildAndShowDerivedSizes()
        {
            var vm = new MainViewModel(new MockBuilder());
            Assert.That(vm.BuildCommand.CanExecute(null), Is.True);
            Assert.That(vm.HasErrors, Is.False);
            Assert.That(vm.NeckDiameterText, Is.EqualTo("67,9 мм"));
            Assert.That(vm.ThreadTurnsText, Is.EqualTo("4"));
        }

        [Test]
        public void DependentHeightsMarkBothFields()
        {
            var vm = new MainViewModel(new MockBuilder()) { NeckHeightText = "19" };
            Assert.That(vm.BuildCommand.CanExecute(null), Is.False);
            Assert.That(vm.GetErrors(nameof(vm.BodyHeightText)), Is.Not.Empty);
            Assert.That(vm.GetErrors(nameof(vm.NeckHeightText)), Is.Not.Empty);
            Assert.That(vm.ThreadTurnsText, Is.EqualTo("7,5"));
            Assert.That(vm.ValidationTitle, Is.EqualTo("Нарушена зависимость H1 и h1."));
            Assert.That(vm.ValidationSummary, Is.EqualTo("Уменьшите h1 до 18 мм или H1 ≥ 76 мм."));
            Assert.That(vm.BodyHeightRangeText, Is.EqualTo("76–80 мм"));
            Assert.That(vm.NeckHeightRangeText, Is.EqualTo("9–18 мм"));
        }

        [Test]
        public void ChangingBodyHeightPreservesNeckInputAndClearsErrors()
        {
            var vm = new MainViewModel(new MockBuilder())
            {
                NeckHeightText = "19", BodyHeightText = "76"
            };
            Assert.That(vm.NeckHeightText, Is.EqualTo("19"));
            Assert.That(vm.BuildCommand.CanExecute(null), Is.True);
            Assert.That(vm.GetErrors(null), Is.Empty);
            Assert.That(vm.ThreadTurnsText, Is.EqualTo("7,5"));
        }

        [TestCase("")]
        [TestCase("текст")]
        [TestCase("1,2.3")]
        public void InvalidInputStaysVisibleAndBlocksBuild(string value)
        {
            var vm = new MainViewModel(new MockBuilder()) { BodyDiameterText = value };
            Assert.That(vm.BodyDiameterText, Is.EqualTo(value));
            Assert.That(vm.GetErrors(nameof(vm.BodyDiameterText)), Is.Not.Empty);
            Assert.That(vm.NeckDiameterText, Is.EqualTo("—"));
            Assert.That(vm.BuildCommand.CanExecute(null), Is.False);
        }

        [TestCase("1,25")]
        [TestCase("1.25")]
        public void DecimalSeparatorsGiveIdenticalTurns(string text)
        {
            var vm = new MainViewModel(new MockBuilder()) { ThreadRunoutText = text };
            Assert.That(vm.HasErrors, Is.False);
            Assert.That(vm.ThreadTurnsText, Is.EqualTo("4,25"));
        }

        [Test]
        public void IndependentErrorsRemainUntilEachIsCorrected()
        {
            var vm = new MainViewModel(new MockBuilder()) { BodyDiameterText = "abc", ThreadRunoutText = "0,9" };
            Assert.That(vm.GetErrors(nameof(vm.BodyDiameterText)), Is.Not.Empty);
            Assert.That(vm.GetErrors(nameof(vm.ThreadRunoutText)), Is.Not.Empty);
            vm.BodyDiameterText = "70";
            Assert.That(vm.GetErrors(nameof(vm.BodyDiameterText)), Is.Empty);
            Assert.That(vm.BuildCommand.CanExecute(null), Is.False);
        }

        [Test]
        public void RibControlsAndCapacityUpdate()
        {
            var model = new MainViewModel(new MockBuilder());
            string capacity = model.CapacityText;
            Assert.That(model.CanSelectRibs, Is.False);
            model.RibsEnabled = true;
            model.RibCount = 3;
            Assert.That(model.CanSelectRibs, Is.True);
            Assert.That(model.CapacityText, Is.EqualTo(capacity));
            model.BodyDiameterText = "80";
            Assert.That(model.CapacityText, Is.Not.EqualTo(capacity));
            model.ResetCommand.Execute(null);
            Assert.That(model.RibsEnabled, Is.False);
            Assert.That(model.RibCount, Is.EqualTo(1));
        }

        [Test]
        public void ResetRestoresEveryFieldAndCommand()
        {
            var vm = new MainViewModel(new MockBuilder()) { BodyDiameterText = "", NeckHeightText = "19",
                BodyHeightText = "65", ThreadPitchText = "3", ThreadRunoutText = "0" };
            vm.ResetCommand.Execute(null);
            Assert.That((vm.BodyDiameterText, vm.BodyHeightText,
                vm.NeckHeightText, vm.ThreadPitchText, vm.ThreadRunoutText), Is.EqualTo(("70", "72", "12", "2", "1,5")));
            Assert.That(vm.BuildCommand.CanExecute(null), Is.True);
        }
        [Test]
        public async Task BuildPassesParametersAndRestoresControls()
        {
            var builder = new MockBuilder();
            var model = new MainViewModel(builder)
            {
                RibsEnabled = true,
                RibCount = 2
            };
            bool blocked = false;
            builder.OnBuild = () => blocked = model.IsBusy
                && !model.BuildCommand.CanExecute(null)
                && !model.ResetCommand.CanExecute(null);
            await model.BuildModel();
            Assert.That(blocked, Is.True);
            Assert.That(builder.LastParameters,
                Is.EqualTo(new JarParameters(RibCount: 2)));
            Assert.That(model.IsBusy, Is.False);
            Assert.That(model.StatusMessage, Is.EqualTo("Модель построена."));
        }

        [Test]
        public async Task BuildFailureRestoresControls()
        {
            var builder = new MockBuilder
            {
                OnBuild = () => throw new InvalidOperationException("Сбой")
            };
            var model = new MainViewModel(builder);
            string? message = null;
            model.BuildFailed += value => message = value;
            await model.BuildModel();
            Assert.That(message, Is.EqualTo("Сбой"));
            Assert.That(model.IsBusy, Is.False);
            Assert.That(model.BuildCommand.CanExecute(null), Is.True);
        }

        [Test]
        public async Task InvalidParametersNeverReachBuilder()
        {
            var builder = new MockBuilder();
            var model = new MainViewModel(builder) { NeckHeightText = "19" };
            await model.BuildModel();
            Assert.That(builder.LastParameters, Is.Null);
            Assert.That(model.CapacityText, Is.EqualTo("—"));
        }

        [TestCase(0)]
        [TestCase(4)]
        public void InvalidRibSelectionBlocksBuild(int count)
        {
            var model = new MainViewModel(new MockBuilder())
            {
                RibsEnabled = true,
                RibCount = count
            };
            Assert.That(model.GetErrors(nameof(model.RibCount)), Is.Not.Empty);
            Assert.That(model.BuildCommand.CanExecute(null), Is.False);
        }
    }
}
