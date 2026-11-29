using System.Collections.ObjectModel;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using NUnit.Framework;
using WPF.MDI;

namespace WPF.MDI.Tests
{
	[TestFixture]
	[Apartment(ApartmentState.STA)]
	public class ChildrenCollectionTests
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

		[Test]
		public void ReplacingChildren_ShowsNewCollectionsChildren()
		{
			CreateShownContainer(1);
			MdiChild oldChild = _container.Children[0];
			MdiChild a = new MdiChild { Title = "A" };
			MdiChild b = new MdiChild { Title = "B" };

			_container.Children = new ObservableCollection<MdiChild> { a, b };
			WpfTestHelper.DoEvents();

			Canvas canvas = WpfTestHelper.CanvasOf(_container);
			Assert.That(canvas.Children, Is.EquivalentTo(new[] { a, b }));
			Assert.That(canvas.Children, Does.Not.Contain(oldChild));
		}

		[Test]
		public void ReplacingChildren_TracksChangesToNewCollection()
		{
			CreateShownContainer(1);
			_container.Children = new ObservableCollection<MdiChild>();
			MdiChild c = new MdiChild { Title = "C" };

			_container.Children.Add(c);
			WpfTestHelper.DoEvents();

			Assert.That(WpfTestHelper.CanvasOf(_container).Children, Does.Contain(c));
		}

		[Test]
		public void ReplacingChildren_IgnoresChangesToOldCollection()
		{
			CreateShownContainer(1);
			ObservableCollection<MdiChild> oldCollection = _container.Children;
			_container.Children = new ObservableCollection<MdiChild>();
			MdiChild stray = new MdiChild { Title = "Stray" };

			oldCollection.Add(stray);
			WpfTestHelper.DoEvents();

			Assert.That(WpfTestHelper.CanvasOf(_container).Children, Does.Not.Contain(stray));
		}

		[Test]
		public void SettingChildrenToNull_Throws()
		{
			_container = new MdiContainer();

			Assert.That(() => _container.Children = null, Throws.ArgumentNullException);
		}
	}
}
