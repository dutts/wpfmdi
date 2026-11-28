using System.Threading;
using System.Windows;
using System.Windows.Controls;
using NUnit.Framework;
using WPF.MDI;

namespace WPF.MDI.Tests
{
	[TestFixture]
	[Apartment(ApartmentState.STA)]
	public class MaximiseTests
	{
		private MdiContainer _container;
		private Window _window;

		[OneTimeSetUp]
		public void ApplicationMustNotExist()
		{
			Assert.That(Application.Current, Is.Null, "Tests must not create an Application object.");
		}

		[TearDown]
		public void CloseWindow()
		{
			if (_window != null)
			{
				_window.Close();
				_window = null;
			}
			_container = null;
		}

		/// <summary>
		/// Builds a container holding one child, shows it and pumps the dispatcher.
		/// </summary>
		private void CreateShownContainer()
		{
			_container = new MdiContainer();
			_container.Children.Add(new MdiChild { Title = "Window 1" });
			_window = WpfTestHelper.ShowInWindow(_container);
			WpfTestHelper.DoEvents();
		}

		/// <summary>
		/// Maximises the active child and pumps the dispatcher.
		/// </summary>
		private void MaximiseActiveChild()
		{
			Assert.That(_container.ActiveMdiChild, Is.Not.Null, "Precondition: a child is active.");
			_container.ActiveMdiChild.WindowState = WindowState.Maximized;
			WpfTestHelper.DoEvents();
		}

		/// <summary>
		/// Gets the child's close button from its template, even if it has been moved into the menu row.
		/// </summary>
		private static Button CloseButtonOf(MdiChild child)
		{
			Button closeButton = (Button)child.Template.FindName("CloseButton", child);
			Assert.That(closeButton, Is.Not.Null, "The child template must provide a CloseButton.");
			return closeButton;
		}

		[Test]
		public void MaximisedChild_ShowsItsCaptionButtonsInMenuRow()
		{
			CreateShownContainer();
			MdiChild child = _container.Children[0];

			MaximiseActiveChild();

			Button closeButton = CloseButtonOf(child);
			Assert.That(_container.Buttons, Is.Not.Null);
			Assert.That(_container.Buttons.Children, Does.Contain(closeButton));
		}

		[Test]
		public void AddingChild_WhileMaximised_ShowsNewChildCaptionButtonsInMenuRow()
		{
			CreateShownContainer();
			MaximiseActiveChild();
			Assert.That(_container.Buttons, Is.Not.Null, "Precondition: caption buttons are in the menu row.");
			MdiChild newChild = new MdiChild { Title = "Window 2" };

			_container.Children.Add(newChild);
			WpfTestHelper.DoEvents();

			Assert.That(_container.ActiveMdiChild, Is.SameAs(newChild));
			Assert.That(newChild.WindowState, Is.EqualTo(WindowState.Maximized));
			Button closeButton = CloseButtonOf(newChild);
			Assert.That(_container.Buttons, Is.Not.Null);
			Assert.That(_container.Buttons.Children, Does.Contain(closeButton));
		}
	}
}
