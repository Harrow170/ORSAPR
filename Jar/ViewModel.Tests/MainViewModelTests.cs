namespace Jar.Tests
{
    using Jar.Core;
    using Jar.ViewModel;
    using NUnit.Framework;

    //TODO: В модульных тестах не надо ставить XML комментарии, т.к. его части отдельно не вызываются, комментарии ставятся только к общим вызываемым частям (константам, например). Для самих тестов достаточно TestName.
    /// <summary>Проверки полей формы и команд построения и сброса.</summary>
    [TestFixture]
    public sealed class MainViewModelTests
    {
        /// <summary>
        /// Проверяет доступность построения и начальные размеры.
        /// </summary>
        [Test]
        public void DefaultsEnableBuildAndShowDerivedSizes()
        {
            var model = new MainViewModel(new MockBuilder());
            Assert.That(model.BuildCommand.CanExecute(null), Is.True);
            Assert.That(model.HasErrors, Is.False);
            Assert.That(model.NeckDiameterText, Is.EqualTo("67,9 мм"));
            Assert.That(model.ThreadTurnsText, Is.EqualTo("4"));
        }

        /// <summary>
        /// Проверяет отметку обоих полей при несовместимых высотах.
        /// </summary>
        [Test]
        public void DependentHeightsMarkBothFields()
        {
            var model = new MainViewModel(new MockBuilder())
            {
                NeckHeightText = "19",
            };
            Assert.That(model.BuildCommand.CanExecute(null), Is.False);
            Assert.That(
                model.GetErrors(nameof(model.BodyHeightText)),
                Is.Not.Empty);
            Assert.That(
                model.GetErrors(nameof(model.NeckHeightText)),
                Is.Not.Empty);
            Assert.That(model.ThreadTurnsText, Is.EqualTo("7,5"));
            Assert.That(
                model.ValidationTitle,
                Is.EqualTo("Нарушена зависимость H1 и h1."));
            Assert.That(
                model.ValidationSummary,
                Is.EqualTo("Уменьшите h1 до 18 мм или H1 ≥ 76 мм."));
            Assert.That(model.BodyHeightRangeText, Is.EqualTo("76–80 мм"));
            Assert.That(model.NeckHeightRangeText, Is.EqualTo("9–18 мм"));
        }

        /// <summary>
        /// Проверяет сохранение высоты горлышка при исправлении корпуса.
        /// </summary>
        [Test]
        public void ChangingBodyHeightPreservesNeckInputAndClearsErrors()
        {
            var model = new MainViewModel(new MockBuilder())
            {
                NeckHeightText = "19",
                BodyHeightText = "76",
            };
            Assert.That(model.NeckHeightText, Is.EqualTo("19"));
            Assert.That(model.BuildCommand.CanExecute(null), Is.True);
            Assert.That(model.GetErrors(null), Is.Empty);
            Assert.That(model.ThreadTurnsText, Is.EqualTo("7,5"));
        }

        /// <summary>
        /// Проверяет сохранение ошибочного ввода и блокировку построения.
        /// </summary>
        /// <param name="value">Ошибочное значение.</param>
        [TestCase("")]
        [TestCase("текст")]
        [TestCase("1,2.3")]
        public void InvalidInputStaysVisibleAndBlocksBuild(string value)
        {
            var model = new MainViewModel(new MockBuilder())
            {
                BodyDiameterText = value,
            };
            Assert.That(model.BodyDiameterText, Is.EqualTo(value));
            Assert.That(
                model.GetErrors(nameof(model.BodyDiameterText)),
                Is.Not.Empty);
            Assert.That(model.NeckDiameterText, Is.EqualTo("—"));
            Assert.That(model.BuildCommand.CanExecute(null), Is.False);
        }

        /// <summary>
        /// Сравнивает число витков при вводе с точкой и запятой.
        /// </summary>
        /// <param name="text">Введённый текст.</param>
        [TestCase("1,25")]
        [TestCase("1.25")]
        public void DecimalSeparatorsGiveIdenticalTurns(string text)
        {
            var model = new MainViewModel(new MockBuilder())
            {
                ThreadRunoutText = text,
            };
            Assert.That(model.HasErrors, Is.False);
            Assert.That(model.ThreadTurnsText, Is.EqualTo("4,25"));
        }

        /// <summary>
        /// Проверяет независимое исправление нескольких ошибок.
        /// </summary>
        [Test]
        public void IndependentErrorsRemainUntilEachIsCorrected()
        {
            var model = new MainViewModel(new MockBuilder())
            {
                BodyDiameterText = "abc",
                ThreadRunoutText = "0,9",
            };
            Assert.That(
                model.GetErrors(nameof(model.BodyDiameterText)),
                Is.Not.Empty);
            Assert.That(
                model.GetErrors(nameof(model.ThreadRunoutText)),
                Is.Not.Empty);
            model.BodyDiameterText = "70";
            Assert.That(
                model.GetErrors(nameof(model.BodyDiameterText)),
                Is.Empty);
            Assert.That(model.BuildCommand.CanExecute(null), Is.False);
        }

        /// <summary>Проверяет выбор рёбер и обновление вместимости.</summary>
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

        /// <summary>
        /// Проверяет восстановление полей и команд после сброса.
        /// </summary>
        [Test]
        public void ResetRestoresEveryFieldAndCommand()
        {
            var model = new MainViewModel(new MockBuilder())
            {
                BodyDiameterText = string.Empty,
                NeckHeightText = "19",
                BodyHeightText = "65",
                ThreadPitchText = "3",
                ThreadRunoutText = "0",
            };
            model.ResetCommand.Execute(null);
            Assert.That(
                (
                    model.BodyDiameterText,
                    model.BodyHeightText,
                    model.NeckHeightText,
                    model.ThreadPitchText,
                    model.ThreadRunoutText),
                Is.EqualTo(("70", "72", "12", "2", "1,5")));
            Assert.That(model.BuildCommand.CanExecute(null), Is.True);
        }

        /// <summary>
        /// Проверяет передачу размеров и разблокировку формы.
        /// </summary>
        /// <returns>Задача проверки построения.</returns>
        [Test]
        public async Task BuildPassesParametersAndRestoresControls()
        {
            var builder = new MockBuilder();
            var model = new MainViewModel(builder)
            {
                RibsEnabled = true,
                RibCount = 2,
            };
            bool blocked = false;
            builder.OnBuild = () =>
                blocked =
                    model.IsBusy
                    && !model.BuildCommand.CanExecute(null)
                    && !model.ResetCommand.CanExecute(null);
            await model.BuildModel();
            Assert.That(blocked, Is.True);
            Assert.That(
                builder.LastParameters,
                Is.EqualTo(new JarParameters(ribCount: 2)));
            Assert.That(model.IsBusy, Is.False);
            Assert.That(model.StatusMessage, Is.EqualTo("Модель построена."));
        }

        /// <summary>
        /// Проверяет разблокировку формы после ошибки построения.
        /// </summary>
        /// <returns>Задача проверки построения.</returns>
        [Test]
        public async Task BuildFailureRestoresControls()
        {
            var builder = new MockBuilder
            {
                OnBuild = () => throw new InvalidOperationException("Сбой"),
            };
            var model = new MainViewModel(builder);
            string? message = null;
            model.BuildFailed += value => message = value;
            await model.BuildModel();
            Assert.That(message, Is.EqualTo("Сбой"));
            Assert.That(model.IsBusy, Is.False);
            Assert.That(model.BuildCommand.CanExecute(null), Is.True);
        }

        /// <summary>
        /// Проверяет, что при ошибках построитель не вызывается.
        /// </summary>
        /// <returns>Задача проверки построения.</returns>
        [Test]
        public async Task InvalidParametersNeverReachBuilder()
        {
            var builder = new MockBuilder();
            var model = new MainViewModel(builder) { NeckHeightText = "19" };
            await model.BuildModel();
            Assert.That(builder.LastParameters, Is.Null);
            Assert.That(model.CapacityText, Is.EqualTo("—"));
        }

        /// <summary>
        /// Проверяет блокировку построения при неверном числе рёбер.
        /// </summary>
        /// <param name="count">Количество рёбер.</param>
        [TestCase(0)]
        [TestCase(4)]
        public void InvalidRibSelectionBlocksBuild(int count)
        {
            var model = new MainViewModel(new MockBuilder())
            {
                RibsEnabled = true,
                RibCount = count,
            };
            Assert.That(
                model.GetErrors(nameof(model.RibCount)),
                Is.Not.Empty);
            Assert.That(model.BuildCommand.CanExecute(null), Is.False);
        }
    }
}
