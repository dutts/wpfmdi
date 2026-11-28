using System.Threading;
using System.Windows;
using System.Windows.Controls;
using NUnit.Framework;
using WPF.MDI;

namespace WPF.MDI.Tests
{
	[TestFixture]
	[Apartment(ApartmentState.STA)]
	public class ThemeTests
	{
		[OneTimeSetUp]
		public void ApplicationMustNotExist()
		{
			Assert.That(Application.Current, Is.Null, "Tests must not create an Application object.");
		}

		[Test]
		public void Constructor_WithoutApplication_DoesNotThrow()
		{
			Assert.That(Application.Current, Is.Null);

			Assert.That(() => new MdiContainer(), Throws.Nothing);
		}

		[Test]
		public void DefaultTheme_IsMergedIntoContainerResources()
		{
			MdiContainer container = new MdiContainer();

			Assert.That(container.Resources.MergedDictionaries, Has.Count.EqualTo(1));
			Assert.That(WpfTestHelper.IsTheme(container.Resources.MergedDictionaries[0], "Aero.xaml"), Is.True);
		}

		[Test]
		public void Theme_Luna_ReplacesAero()
		{
			MdiContainer container = new MdiContainer();

			container.Theme = ThemeType.Luna;

			Assert.That(WpfTestHelper.ThemeDictionaries(container), Has.Length.EqualTo(1));
			Assert.That(WpfTestHelper.IsTheme(WpfTestHelper.ThemeDictionary(container), "Luna.xaml"), Is.True);
		}

		[Test]
		public void Theme_Generic_RemovesThemeDictionary()
		{
			MdiContainer container = new MdiContainer();
			container.Theme = ThemeType.Luna;

			container.Theme = ThemeType.Generic;

			Assert.That(WpfTestHelper.ThemeDictionaries(container), Is.Empty);
		}

		[Test]
		public void Theme_SwitchedRepeatedly_LeavesSingleDictionary()
		{
			MdiContainer container = new MdiContainer();

			container.Theme = ThemeType.Luna;
			container.Theme = ThemeType.Aero;
			container.Theme = ThemeType.Luna;
			container.Theme = ThemeType.Aero;

			Assert.That(WpfTestHelper.ThemeDictionaries(container), Has.Length.EqualTo(1));
			Assert.That(WpfTestHelper.IsTheme(WpfTestHelper.ThemeDictionary(container), "Aero.xaml"), Is.True);
		}

		[Test]
		public void TwoContainers_HaveIndependentThemes()
		{
			MdiContainer containerA = new MdiContainer();
			MdiContainer containerB = new MdiContainer();

			containerA.Theme = ThemeType.Luna;

			Assert.That(WpfTestHelper.ThemeDictionaries(containerA), Has.Length.EqualTo(1));
			Assert.That(WpfTestHelper.IsTheme(WpfTestHelper.ThemeDictionary(containerA), "Luna.xaml"), Is.True);
			Assert.That(WpfTestHelper.ThemeDictionaries(containerB), Has.Length.EqualTo(1));
			Assert.That(WpfTestHelper.IsTheme(WpfTestHelper.ThemeDictionary(containerB), "Aero.xaml"), Is.True);
		}

		[Test]
		public void ReplacingResourcesDuringInitialisation_ReMergesTheme()
		{
			MdiContainer container = new MdiContainer();

			container.BeginInit();
			container.Resources = new ResourceDictionary();
			container.EndInit();

			Assert.That(WpfTestHelper.ThemeDictionaries(container), Has.Length.EqualTo(1));
			Assert.That(WpfTestHelper.IsTheme(WpfTestHelper.ThemeDictionary(container), "Aero.xaml"), Is.True);
		}

		[Test]
		public void ThemeDictionary_HasLowestPrecedence()
		{
			MdiContainer container = new MdiContainer();
			ResourceDictionary consumerDictionary = new ResourceDictionary();
			container.Resources.MergedDictionaries.Add(consumerDictionary);

			container.Theme = ThemeType.Luna;

			Assert.That(WpfTestHelper.IsTheme(container.Resources.MergedDictionaries[0], "Luna.xaml"), Is.True);
			Assert.That(container.Resources.MergedDictionaries, Does.Contain(consumerDictionary));
			Assert.That(container.Resources.MergedDictionaries.IndexOf(consumerDictionary), Is.GreaterThan(0));
		}

		[Test]
		public void Theme_AppliesStyleToChildren()
		{
			MdiContainer container = new MdiContainer();
			MdiChild child = new MdiChild { Title = "Window 1" };
			container.Children.Add(child);
			Window window = WpfTestHelper.ShowInWindow(container);
			try
			{
				Assert.That(child.Template, Is.Not.Null);
				Assert.That(child.Template.FindName("CloseButton", child), Is.Not.Null);

				container.Theme = ThemeType.Luna;
				WpfTestHelper.DoEvents();

				Assert.That(child.Template, Is.Not.Null);
			}
			finally
			{
				window.Close();
			}
		}
	}
}
