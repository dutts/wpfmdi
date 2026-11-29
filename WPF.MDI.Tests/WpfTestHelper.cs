using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WPF.MDI;

namespace WPF.MDI.Tests
{
	/// <summary>
	/// Shared helpers for tests that need a WPF dispatcher, windows and theme inspection.
	/// </summary>
	internal static class WpfTestHelper
	{
		/// <summary>
		/// Pumps the dispatcher so that queued Loaded events and layout passes run.
		/// </summary>
		public static void DoEvents()
		{
			Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
		}

		/// <summary>
		/// Shows the container in an off-screen-friendly window and pumps the dispatcher.
		/// The caller must close the returned window.
		/// </summary>
		public static Window ShowInWindow(MdiContainer container)
		{
			Window window = new Window
			{
				Width = 800,
				Height = 600,
				ShowInTaskbar = false,
				ShowActivated = false,
				WindowStartupLocation = WindowStartupLocation.Manual,
				Left = 0,
				Top = 0,
				Content = container
			};
			window.Show();
			DoEvents();
			return window;
		}

		/// <summary>
		/// Gets the scroll viewer hosting the container's window canvas.
		/// </summary>
		public static ScrollViewer ScrollViewerOf(MdiContainer container)
		{
			return (ScrollViewer)((Grid)container.Content).Children[1];
		}

		/// <summary>
		/// Gets the canvas that holds the container's child windows.
		/// </summary>
		public static Canvas CanvasOf(MdiContainer container)
		{
			return (Canvas)ScrollViewerOf(container).Content;
		}

		/// <summary>
		/// Returns true if the dictionary was loaded from the named theme file (for example "Aero.xaml").
		/// </summary>
		public static bool IsTheme(ResourceDictionary dictionary, string fileName)
		{
			return dictionary.Source != null && dictionary.Source.OriginalString.EndsWith(fileName, StringComparison.Ordinal);
		}

		/// <summary>
		/// Gets the merged dictionaries of the container that are Aero or Luna theme dictionaries.
		/// </summary>
		public static ResourceDictionary[] ThemeDictionaries(MdiContainer container)
		{
			return container.Resources.MergedDictionaries
				.Where(rd => IsTheme(rd, "Aero.xaml") || IsTheme(rd, "Luna.xaml"))
				.ToArray();
		}

		/// <summary>
		/// Gets the container's single theme dictionary; fails if there is not exactly one.
		/// </summary>
		public static ResourceDictionary ThemeDictionary(MdiContainer container)
		{
			return ThemeDictionaries(container).Single();
		}
	}
}
