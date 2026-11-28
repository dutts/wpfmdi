using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using NUnit.Framework;
using WPF.MDI;

namespace WPF.MDI.Tests
{
	[TestFixture]
	[Apartment(ApartmentState.STA)]
	public class CloseAllTests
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
		/// Builds a container holding the given number of children, shows it and pumps the dispatcher.
		/// </summary>
		private void CreateShownContainer(int childCount)
		{
			_container = new MdiContainer();
			for (int i = 1; i <= childCount; i++)
				_container.Children.Add(new MdiChild { Title = "Window " + i });
			_window = WpfTestHelper.ShowInWindow(_container);
			WpfTestHelper.DoEvents();
		}

		/// <summary>
		/// Maximises the active child and asserts that the container reacted.
		/// </summary>
		private void MaximiseActiveChild()
		{
			Assert.That(_container.ActiveMdiChild, Is.Not.Null, "Precondition: a child is active.");
			_container.ActiveMdiChild.WindowState = WindowState.Maximized;
			WpfTestHelper.DoEvents();
		}

		[Test]
		public void Clear_ResetsActiveChild()
		{
			CreateShownContainer(2);
			Assert.That(_container.ActiveMdiChild, Is.Not.Null, "Precondition: a child is active.");

			_container.Children.Clear();
			WpfTestHelper.DoEvents();

			Assert.That(_container.ActiveMdiChild, Is.Null);
		}

		[Test]
		public void Clear_WhileMaximised_RemovesCaptionButtonsFromMenuRow()
		{
			CreateShownContainer(2);
			MaximiseActiveChild();
			Assert.That(_container.Buttons, Is.Not.Null, "Precondition: caption buttons are in the menu row.");

			_container.Children.Clear();
			WpfTestHelper.DoEvents();

			Assert.That(_container.Buttons, Is.Null);
		}

		[Test]
		public void Clear_WhileMaximised_RestoresScrollBars()
		{
			CreateShownContainer(2);
			MaximiseActiveChild();
			ScrollViewer scrollViewer = WpfTestHelper.ScrollViewerOf(_container);
			Assert.That(scrollViewer.HorizontalScrollBarVisibility, Is.EqualTo(ScrollBarVisibility.Hidden), "Precondition: horizontal scroll bar hidden.");
			Assert.That(scrollViewer.VerticalScrollBarVisibility, Is.EqualTo(ScrollBarVisibility.Hidden), "Precondition: vertical scroll bar hidden.");

			_container.Children.Clear();
			WpfTestHelper.DoEvents();

			Assert.That(scrollViewer.HorizontalScrollBarVisibility, Is.EqualTo(ScrollBarVisibility.Auto));
			Assert.That(scrollViewer.VerticalScrollBarVisibility, Is.EqualTo(ScrollBarVisibility.Auto));
		}

		[Test]
		public void Clear_RaisesMdiChildTitleChanged()
		{
			CreateShownContainer(2);
			int raisedCount = 0;
			List<MdiChild> activeChildAtRaise = new List<MdiChild>();
			_container.MdiChildTitleChanged += (sender, args) =>
			{
				raisedCount++;
				activeChildAtRaise.Add(_container.ActiveMdiChild);
			};

			_container.Children.Clear();
			WpfTestHelper.DoEvents();

			Assert.That(raisedCount, Is.GreaterThanOrEqualTo(1));
			Assert.That(activeChildAtRaise, Does.Contain(null));
		}

		[Test]
		public void Clear_ResetsNewWindowOffset()
		{
			CreateShownContainer(3);
			_container.Children.Clear();
			MdiChild newChild = new MdiChild { Title = "New window" };

			_container.Children.Add(newChild);
			WpfTestHelper.DoEvents();

			Assert.That(newChild.Position, Is.EqualTo(new Point(0, 0)));
		}

		[Test]
		public void ClosingLastMaximisedChild_ResetsState()
		{
			CreateShownContainer(1);
			MdiChild child = _container.Children[0];
			MaximiseActiveChild();
			ScrollViewer scrollViewer = WpfTestHelper.ScrollViewerOf(_container);

			child.Close();
			WpfTestHelper.DoEvents();

			Assert.That(_container.ActiveMdiChild, Is.Null);
			Assert.That(_container.Buttons, Is.Null);
			Assert.That(scrollViewer.HorizontalScrollBarVisibility, Is.EqualTo(ScrollBarVisibility.Auto));
			Assert.That(scrollViewer.VerticalScrollBarVisibility, Is.EqualTo(ScrollBarVisibility.Auto));
		}
	}
}
