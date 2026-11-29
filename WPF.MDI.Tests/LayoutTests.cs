using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using NUnit.Framework;
using WPF.MDI;

namespace WPF.MDI.Tests
{
	[TestFixture]
	[Apartment(ApartmentState.STA)]
	public class LayoutTests
	{
		private const double Tolerance = 0.5;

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
		/// Applies the layout and pumps the dispatcher.
		/// </summary>
		private void ApplyLayout(MdiLayout layout)
		{
			_container.MdiLayout = layout;
			WpfTestHelper.DoEvents();
		}

		/// <summary>
		/// Gets the rectangles of all children, sorted by X then Y.
		/// </summary>
		private List<Rect> ActualTiles()
		{
			return Sorted(_container.Children
				.Select(child => new Rect(child.Position.X, child.Position.Y, child.Width, child.Height)));
		}

		/// <summary>
		/// Computes the expected tiles: the given number of columns of equal width, the last
		/// (n % cols) columns holding one extra window, each column stacked from the top.
		/// </summary>
		private static List<Rect> ExpectedTiles(int cols, int n, double width, double height)
		{
			List<Rect> tiles = new List<Rect>();
			double columnWidth = width / cols;
			for (int column = 0; column < cols; column++)
			{
				int count = n / cols + (column >= cols - n % cols ? 1 : 0);
				double tileHeight = height / count;
				for (int row = 0; row < count; row++)
					tiles.Add(new Rect(column * columnWidth, row * tileHeight, columnWidth, tileHeight));
			}
			return Sorted(tiles);
		}

		private static List<Rect> Sorted(IEnumerable<Rect> rectangles)
		{
			return rectangles.OrderBy(r => r.X).ThenBy(r => r.Y).ToList();
		}

		private static void AssertTilesMatch(List<Rect> expected, List<Rect> actual)
		{
			Assert.That(actual, Has.Count.EqualTo(expected.Count));
			for (int i = 0; i < expected.Count; i++)
			{
				string message = "Tile " + i + ": expected " + expected[i] + " but was " + actual[i];
				Assert.That(actual[i].X, Is.EqualTo(expected[i].X).Within(Tolerance), message);
				Assert.That(actual[i].Y, Is.EqualTo(expected[i].Y).Within(Tolerance), message);
				Assert.That(actual[i].Width, Is.EqualTo(expected[i].Width).Within(Tolerance), message);
				Assert.That(actual[i].Height, Is.EqualTo(expected[i].Height).Within(Tolerance), message);
			}
		}

		private void AssertTiled(MdiLayout layout, int windowCount, int expectedColumns)
		{
			CreateShownContainer(windowCount);

			ApplyLayout(layout);

			AssertTilesMatch(
				ExpectedTiles(expectedColumns, windowCount, _container.ActualWidth, _container.InnerHeight),
				ActualTiles());
		}

		[Test]
		public void TileHorizontal_ThreeWindows_StacksInOneColumn()
		{
			AssertTiled(MdiLayout.TileHorizontal, 3, 1);
		}

		[Test]
		public void TileVertical_ThreeWindows_PlacesSideBySide()
		{
			AssertTiled(MdiLayout.TileVertical, 3, 3);
		}

		[Test]
		public void TileHorizontal_FiveWindows_UsesTwoColumnsWithExtraInLastColumn()
		{
			AssertTiled(MdiLayout.TileHorizontal, 5, 2);
		}

		[Test]
		public void TileVertical_FiveWindows_UsesTwoColumnsWithExtraInLastColumn()
		{
			AssertTiled(MdiLayout.TileVertical, 5, 2);
		}

		[Test]
		public void TileVertical_SevenWindows_UsesThreeColumns()
		{
			AssertTiled(MdiLayout.TileVertical, 7, 3);
		}

		[Test]
		public void Tile_ResetsMdiLayoutToArrangeIcons()
		{
			CreateShownContainer(3);

			ApplyLayout(MdiLayout.TileHorizontal);

			Assert.That(_container.MdiLayout, Is.EqualTo(MdiLayout.ArrangeIcons));
		}

		[Test]
		public void TileHorizontal_AllWindowsMinimised_DoesNotThrow()
		{
			CreateShownContainer(2);
			MinimiseAll();

			Assert.That(() => _container.MdiLayout = MdiLayout.TileHorizontal, Throws.Nothing);
		}

		[Test]
		public void TileVertical_AllWindowsMinimised_DoesNotThrow()
		{
			CreateShownContainer(2);
			MinimiseAll();

			Assert.That(() => _container.MdiLayout = MdiLayout.TileVertical, Throws.Nothing);
		}

		[Test]
		public void NarrowContainer_MinimisingChild_DoesNotThrow()
		{
			CreateShownContainer(2);
			_container.Width = 100;
			WpfTestHelper.DoEvents();

			Assert.That(() => _container.Children[0].WindowState = WindowState.Minimized, Throws.Nothing);
		}

		[Test]
		public void NarrowContainer_ArrangingMinimisedWindows_DoesNotThrow()
		{
			CreateShownContainer(2);
			MinimiseAll();
			_container.Width = 100;
			WpfTestHelper.DoEvents();

			Assert.That(() => _container.MdiLayout = MdiLayout.Cascade, Throws.Nothing);
		}

		private void MinimiseAll()
		{
			foreach (MdiChild child in _container.Children)
				child.WindowState = WindowState.Minimized;
			WpfTestHelper.DoEvents();
		}
	}
}
