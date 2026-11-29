using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Collections.Generic;
using System.Windows.Input;
using System.Windows.Data;

namespace WPF.MDI
{
	[ContentProperty("Children")]
	public class MdiContainer : UserControl
	{
		#region Constants

		/// <summary>
		/// Offset for iniial placement of window, and for cascade mode.
		/// </summary>
		const int WindowOffset = 25;

		#endregion

		#region Dependency Properties

		/// <summary>
		/// Identifies the WPF.MDI.MdiContainer.Theme dependency property.
		/// </summary>
		/// <returns>The identifier for the WPF.MDI.MdiContainer.Theme property.</returns>
		public static readonly DependencyProperty ThemeProperty =
			DependencyProperty.Register("Theme", typeof(ThemeType), typeof(MdiContainer),
			new UIPropertyMetadata(ThemeType.Aero, new PropertyChangedCallback(ThemeValueChanged)));

		/// <summary>
		/// Identifies the WPF.MDI.MdiContainer.Menu dependency property.
		/// </summary>
		/// <returns>The identifier for the WPF.MDI.MdiContainer.Menu property.</returns>
		public static readonly DependencyProperty MenuProperty =
			DependencyProperty.Register("Menu", typeof(UIElement), typeof(MdiContainer),
			new UIPropertyMetadata(null, new PropertyChangedCallback(MenuValueChanged)));

		/// <summary>
		/// Identifies the WPF.MDI.MdiContainer.MdiLayout dependency property.
		/// </summary>
		/// <returns>The identifier for the WPF.MDI.MdiContainer.MdiLayout property.</returns>
		public static readonly DependencyProperty MdiLayoutProperty =
			DependencyProperty.Register("MdiLayout", typeof(MdiLayout), typeof(MdiContainer),
			new UIPropertyMetadata(MdiLayout.ArrangeIcons, new PropertyChangedCallback(MdiLayoutValueChanged)));

		/// <summary>
		/// Identifies the WPF.MDI.MdiContainer.ActiveMdiChild dependency property.
		/// </summary>
		/// <returns>The identifier for the WPF.MDI.ActiveMdiChild.MdiLayout property.</returns>
		public static readonly DependencyProperty ActiveMdiChildProperty =
			DependencyProperty.Register("ActiveMdiChild", typeof(MdiChild), typeof(MdiContainer),
			new UIPropertyMetadata(null, new PropertyChangedCallback(ActiveMdiChildValueChanged)));

		/// <summary>
		/// Identifies the WPF.MDI.MdiContainer.Buttons dependency property.
		/// </summary>
		/// <returns>The identifier for the WPF.MDI.ActiveMdiChild.Buttons property.</returns>
		internal static readonly DependencyProperty ButtonsProperty =
			DependencyProperty.Register("Buttons", typeof(Panel), typeof(MdiContainer),
			new UIPropertyMetadata(null, new PropertyChangedCallback(ButtonsValueChanged)));

		#endregion

		#region Property Accessors

		/// <summary>
		/// Gets or sets the container theme.
		/// The default is determined by the operating system.
		/// This is a dependency property.
		/// </summary>
		/// <value>The container theme.</value>
		public ThemeType Theme
		{
			get { return (ThemeType)GetValue(ThemeProperty); }
			set { SetValue(ThemeProperty, value); }
		}

		/// <summary>
		/// Gets or sets the element to display as menu.
		/// Window buttons in maximized mode will be on the same level.
		/// This is a dependency property.
		/// </summary>
		/// <value>Element to be placed in menu row.</value>
		public UIElement Menu
		{
			get { return (UIElement)GetValue(MenuProperty); }
			set { SetValue(MenuProperty, value); }
		}

		/// <summary>
		/// Gets or sets the element to display as menu.
		/// Window buttons in maximized mode will be on the same level.
		/// This is a dependency property.
		/// </summary>
		/// <value>Mdi layout.</value>
		public MdiLayout MdiLayout
		{
			get { return (MdiLayout)GetValue(MdiLayoutProperty); }
			set { SetValue(MdiLayoutProperty, value); }
		}
		
		/// <summary>
		/// Gets active MDI child. Null if no one.
		/// This is a dependency property.
		/// </summary>
		/// <value>Active Mdi Child.</value>
		public MdiChild ActiveMdiChild
		{
			get { return (MdiChild)GetValue(ActiveMdiChildProperty); }
			internal set { SetValue(ActiveMdiChildProperty, value); }
		}

		/// <summary>
		/// Buttons on top; null for non-maximized mode;
		/// </summary>
		/// <value>Buttons panel.</value>
		internal Panel Buttons
		{
			get { return (Panel)GetValue(ButtonsProperty); }
			set { SetValue(ButtonsProperty, value); }
		}

		/// <summary>
		/// Gets correct canvas height for internal usage.
		/// </summary>
		internal double InnerHeight
		{
			get { return ActualHeight - _topPanel.ActualHeight; }
		}

		#endregion

		#region Member Declarations

		/// <summary>
		/// Gets or sets the child elements.
		/// Replacing the collection re-synchronises the displayed windows with the new collection.
		/// </summary>
		/// <value>The child elements. Null is not allowed.</value>
		/// <exception cref="ArgumentNullException">Thrown when the value is null.</exception>
		public ObservableCollection<MdiChild> Children
		{
			get { return _children; }
			set
			{
				if (value == null)
					throw new ArgumentNullException("value");
				if (value == _children)
					return;

				_children.CollectionChanged -= Children_CollectionChanged;
				_children = value;
				_children.CollectionChanged += Children_CollectionChanged;

				_windowCanvas.Children.Clear();
				ResetEmptyContainerState();
				foreach (MdiChild child in _children)
					AddChild(child);
				InvalidateSize();
			}
		}

		/// <summary>
		/// Backing field for <see cref="Children"/>.
		/// </summary>
		private ObservableCollection<MdiChild> _children;

		private Canvas _windowCanvas;

		/// <summary>
		/// Contains user-specified element.
		/// </summary>
		private Border _menu;

		/// <summary>
		/// Contains window buttons in maximized mode.
		/// </summary>
		private Border _buttons;

		/// <summary>
		/// Container for _buttons and _menu.
		/// </summary>
		private Panel _topPanel;

		/// <summary>
		/// Offset for new window.
		/// </summary>
		private double _windowOffset;

		/// <summary>
		/// Scroll viewer hosting the window canvas.
		/// </summary>
		private ScrollViewer _scrollViewer;

		/// <summary>
		/// Theme dictionary merged into this container's resources; null for the generic theme.
		/// </summary>
		private ResourceDictionary _themeDictionary;

		#endregion

		#region Constructor

		/// <summary>
		/// Initializes a new instance of the <see cref="MdiContainer"/> class.
		/// </summary>
		public MdiContainer()
		{
			Background = Brushes.DarkGray;
			Focusable = IsTabStop = false;

			_children = new ObservableCollection<MdiChild>();
			_children.CollectionChanged += Children_CollectionChanged;

			Grid gr = new Grid();
			gr.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
			gr.RowDefinitions.Add(new RowDefinition());

			_topPanel = new DockPanel { Background = SystemColors.MenuBrush };
			_topPanel.Children.Add(_menu = new Border());
			DockPanel.SetDock(_menu, Dock.Left);
			_topPanel.Children.Add(_buttons = new Border());
			DockPanel.SetDock(_buttons, Dock.Right);
			_topPanel.SizeChanged += MdiContainer_SizeChanged;
			_topPanel.Children.Add(new UIElement());
			gr.Children.Add(_topPanel);

			_scrollViewer = new ScrollViewer {
				Content = _windowCanvas = new Canvas(),
				HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
				VerticalScrollBarVisibility = ScrollBarVisibility.Auto
			};
			gr.Children.Add(_scrollViewer);
			Grid.SetRow(_scrollViewer, 1);
			Content = gr;

			if (Environment.OSVersion.Version.Major > 5)
				ThemeValueChanged(this, new DependencyPropertyChangedEventArgs(ThemeProperty, Theme, ThemeType.Aero));
			else
				ThemeValueChanged(this, new DependencyPropertyChangedEventArgs(ThemeProperty, Theme, ThemeType.Luna));

			Loaded += MdiContainer_Loaded;
			SizeChanged += MdiContainer_SizeChanged;
			KeyDown += new System.Windows.Input.KeyEventHandler(MdiContainer_KeyDown);
		}

		static void MdiContainer_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
		{
			MdiContainer mdiContainer = (MdiContainer)sender;
			if (mdiContainer.Children.Count < 2)
				return;
			switch (e.Key)
			{
				case Key.Tab:
					if (e.KeyboardDevice.Modifiers == ModifierKeys.Control)
					{
						int minZindex = Panel.GetZIndex(mdiContainer.Children[0]);
						foreach (MdiChild mdiChild in mdiContainer.Children)
							if (Panel.GetZIndex(mdiChild) < minZindex)
								minZindex = Panel.GetZIndex(mdiChild);
						Panel.SetZIndex(mdiContainer.GetTopChild(), minZindex - 1);
						mdiContainer.GetTopChild().Focus();
						e.Handled = true;
					}
					break;
			}
		}

		/// <summary>
		/// Re-merges the theme dictionary when initialisation ends.
		/// XAML such as <c>&lt;mdi:MdiContainer.Resources&gt;</c> replaces the
		/// <see cref="FrameworkElement.Resources"/> dictionary between <c>BeginInit</c> and
		/// <c>EndInit</c>, after the constructor has merged the theme, so the theme must be merged again.
		/// <c>EndInit</c> is used rather than <c>OnInitialized</c> because the constructor already marks
		/// the container as initialised, so <c>OnInitialized</c> does not run again.
		/// </summary>
		public override void EndInit()
		{
			base.EndInit();
			EnsureThemeDictionary();
		}

		/// <summary>
		/// Merges the current theme dictionary into this container's resources if it is not already present.
		/// It is inserted at index 0, which gives the theme the lowest precedence among the merged
		/// dictionaries, so styles a consumer places in the container's own resources (direct entries
		/// or their own merged dictionaries) still override it.
		/// </summary>
		private void EnsureThemeDictionary()
		{
			if (_themeDictionary != null && !Resources.MergedDictionaries.Contains(_themeDictionary))
				Resources.MergedDictionaries.Insert(0, _themeDictionary);
		}

		#endregion

		#region Container Events

		/// <summary>
		/// Handles the Loaded event of the MdiContainer control.
		/// </summary>
		/// <param name="sender">The source of the event.</param>
		/// <param name="e">The <see cref="System.Windows.RoutedEventArgs"/> instance containing the event data.</param>
		private void MdiContainer_Loaded(object sender, RoutedEventArgs e)
		{
			Window wnd = Window.GetWindow(this);
			if (wnd != null)
			{
				wnd.Activated += MdiContainer_Activated;
				wnd.Deactivated += MdiContainer_Deactivated;
			}

			_windowCanvas.Width = _windowCanvas.ActualWidth;
			_windowCanvas.Height = _windowCanvas.ActualHeight;

			_windowCanvas.VerticalAlignment = VerticalAlignment.Top;
			_windowCanvas.HorizontalAlignment = HorizontalAlignment.Left;

			InvalidateSize();
		}

		/// <summary>
		/// Handles the Activated event of the MdiContainer control.
		/// </summary>
		/// <param name="sender">The source of the event.</param>
		/// <param name="e">The <see cref="System.EventArgs"/> instance containing the event data.</param>
		private void MdiContainer_Activated(object sender, EventArgs e)
		{
			if (ActiveMdiChild == null)
				return;
			ActiveMdiChild.Focused = true;
		}

		/// <summary>
		/// Handles the Deactivated event of the MdiContainer control.
		/// </summary>
		/// <param name="sender">The source of the event.</param>
		/// <param name="e">The <see cref="System.EventArgs"/> instance containing the event data.</param>
		private void MdiContainer_Deactivated(object sender, EventArgs e)
		{
			if (Children.Count == 0)
				return;

			for (int i = 0; i < Children.Count; i++)
				if (Children[i].WindowState != WindowState.Maximized)
					Children[i].Focused = false;
		}

		/// <summary>
		/// Handles the SizeChanged event of the MdiContainer control.
		/// </summary>
		/// <param name="sender">The source of the event.</param>
		/// <param name="e">The <see cref="System.Windows.SizeChangedEventArgs"/> instance containing the event data.</param>
		private void MdiContainer_SizeChanged(object sender, SizeChangedEventArgs e)
		{
			if (Children.Count == 0)
				return;

			for (int i = 0; i < Children.Count; i++)
			{
				MdiChild mdiChild = Children[i];
				if (mdiChild.WindowState == WindowState.Maximized)
				{
					mdiChild.Width = ActualWidth;
					mdiChild.Height = ActualHeight;
				}
				if (mdiChild.WindowState == WindowState.Minimized)
				{
					mdiChild.Position = new Point(mdiChild.Position.X, mdiChild.Position.Y + e.NewSize.Height - e.PreviousSize.Height);
				}
			}
		}

		#endregion

		#region ObservableCollection Events

		/// <summary>
		/// Handles the CollectionChanged event of the Children control.
		/// </summary>
		/// <param name="sender">The source of the event.</param>
		/// <param name="e">The <see cref="System.Collections.Specialized.NotifyCollectionChangedEventArgs"/> instance containing the event data.</param>
		private void Children_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
		{
			switch (e.Action)
			{
				case NotifyCollectionChangedAction.Add:
					AddChild(Children[e.NewStartingIndex]);
					break;
				case NotifyCollectionChangedAction.Remove:
					{
						MdiChild oldChild = (MdiChild)e.OldItems[0];
						_windowCanvas.Children.Remove(oldChild);
						MdiChild newChild = GetTopChild();

						ActiveMdiChild = newChild;
						if (newChild != null && oldChild.WindowState == WindowState.Maximized)
							newChild.WindowState = WindowState.Maximized;

						if (Children.Count == 0)
							ResetEmptyContainerState();
					}
					break;
				case NotifyCollectionChangedAction.Reset:
					_windowCanvas.Children.Clear();
					ResetEmptyContainerState();
					break;
			}
			InvalidateSize();
		}

		/// <summary>
		/// Adds a child to the window canvas, wiring up activation and positioning it.
		/// </summary>
		/// <param name="mdiChild">The child to add.</param>
		private void AddChild(MdiChild mdiChild)
		{
			MdiChild topChild = ActiveMdiChild;

			// Must be subscribed first: MdiChild only moves its caption buttons into the menu row when it is already the active child.
			mdiChild.Loaded += (s, a) => ActiveMdiChild = mdiChild;
			if (topChild != null && topChild.WindowState == WindowState.Maximized)
				mdiChild.Loaded += (s, a) => mdiChild.WindowState = WindowState.Maximized;

			if (mdiChild.Position.X < 0 || mdiChild.Position.Y < 0)
				mdiChild.Position = new Point(_windowOffset, _windowOffset);
			_windowCanvas.Children.Add(mdiChild);

			_windowOffset += WindowOffset;
			if (_windowOffset + mdiChild.Width > ActualWidth)
				_windowOffset = 0;
			if (_windowOffset + mdiChild.Height > ActualHeight)
				_windowOffset = 0;
		}

		/// <summary>
		/// Restores the container's non-maximised state once no children remain.
		/// </summary>
		private void ResetEmptyContainerState()
		{
			ActiveMdiChild = null;
			Buttons = null;
			_scrollViewer.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
			_scrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
			_windowOffset = 0;
		}

		#endregion

		/// <summary>
		/// Invalidates the size checking to see if the furthest
		/// child point exceeds the current height and width.
		/// </summary>
		internal void InvalidateSize()
		{
			Point largestPoint = new Point(0, 0);

			for (int i = 0; i < Children.Count; i++)
			{
				MdiChild mdiChild = Children[i];

				Point farPosition = new Point(mdiChild.Position.X + mdiChild.Width, mdiChild.Position.Y + mdiChild.Height);

				if (farPosition.X > largestPoint.X)
					largestPoint.X = farPosition.X;

				if (farPosition.Y > largestPoint.Y)
					largestPoint.Y = farPosition.Y;
			}

			if (_windowCanvas.Width != largestPoint.X)
				_windowCanvas.Width = largestPoint.X;

			if (_windowCanvas.Height != largestPoint.Y)
				_windowCanvas.Height = largestPoint.Y;
		}

		/// <summary>
		/// Gets MdiChild with maximum ZIndex.
		/// </summary>
		internal MdiChild GetTopChild()
		{
			if (Children.Count < 1)
				return null;

			int index = 0, maxZindex = Panel.GetZIndex(Children[0]);
			for (int i = 1, zindex; i < Children.Count; i++)
			{
				zindex = Panel.GetZIndex(Children[i]);
				if (zindex > maxZindex)
				{
					maxZindex = zindex;
					index = i;
				}
			}
			return Children[index];
		}

		#region Dependency Property Events

		/// <summary>
		/// Dependency property event once the theme value has changed.
		/// </summary>
		/// <param name="sender">The sender.</param>
		/// <param name="e">The <see cref="System.Windows.DependencyPropertyChangedEventArgs"/> instance containing the event data.</param>
		private static void ThemeValueChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
		{
			MdiContainer mdiContainer = (MdiContainer)sender;
			ThemeType themeType = (ThemeType)e.NewValue;

			bool max_mode = mdiContainer.ActiveMdiChild != null && mdiContainer.ActiveMdiChild.WindowState == WindowState.Maximized;
			if (max_mode)
				mdiContainer.ActiveMdiChild.WindowState = WindowState.Normal;

			if (mdiContainer._themeDictionary != null)
				mdiContainer.Resources.MergedDictionaries.Remove(mdiContainer._themeDictionary);
			mdiContainer._themeDictionary = null;

			switch (themeType)
			{
				case ThemeType.Luna:
					mdiContainer._themeDictionary = new ResourceDictionary { Source = new Uri(@"/WPF.MDI;component/Themes/Luna.xaml", UriKind.Relative) };
					break;
				case ThemeType.Aero:
					mdiContainer._themeDictionary = new ResourceDictionary { Source = new Uri(@"/WPF.MDI;component/Themes/Aero.xaml", UriKind.Relative) };
					break;
			}

			mdiContainer.EnsureThemeDictionary();

			//if (max_mode)
			//    mdiContainer.ActiveMdiChild.WindowState = WindowState.Maximized;
		}

		/// <summary>
		/// Dependency property event once the menu element has changed.
		/// </summary>
		/// <param name="sender">The sender.</param>
		/// <param name="e">The <see cref="System.Windows.DependencyPropertyChangedEventArgs"/> instance containing the event data.</param>
		private static void MenuValueChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
		{
			MdiContainer mdiContainer = (MdiContainer)sender;
			UIElement menu = (UIElement)e.NewValue;

			mdiContainer._menu.Child = menu;
		}

		/// <summary>
		/// Dependency property event once the MDI layout value has changed.
		/// </summary>
		/// <param name="sender">The sender.</param>
		/// <param name="e">The <see cref="System.Windows.DependencyPropertyChangedEventArgs"/> instance containing the event data.</param>
		private static void MdiLayoutValueChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
		{
			MdiContainer mdiContainer = (MdiContainer)sender;
			MdiLayout value = (MdiLayout)e.NewValue;

			if (value == MdiLayout.ArrangeIcons ||
				mdiContainer.Children.Count < 1)
				return;

			// 1. WindowState.Maximized -> WindowState.Normal
			List<MdiChild> minimizedWindows = new List<MdiChild>(),
				normalWindows = new List<MdiChild>();
			foreach (MdiChild mdiChild in mdiContainer.Children)
				switch (mdiChild.WindowState)
				{
					case WindowState.Minimized:
						minimizedWindows.Add(mdiChild);
						break;
					case WindowState.Maximized:
						mdiChild.WindowState = WindowState.Normal;
						normalWindows.Add(mdiChild);
						break;
					default:
						normalWindows.Add(mdiChild);
						break;
				}

			minimizedWindows.Sort(new MdiChildComparer());
			normalWindows.Sort(new MdiChildComparer());

			// 2. Arrange minimized windows
			double containerHeight = mdiContainer.InnerHeight;
			for (int i = 0; i < minimizedWindows.Count; i++)
			{
				MdiChild mdiChild = minimizedWindows[i];
				// At least one per row, otherwise a container narrower than a minimised window divides by zero.
				int capacity = Math.Max(1, Convert.ToInt32(mdiContainer.ActualWidth) / MdiChild.MinimizedWidth),
					row = i / capacity + 1,
					col = i % capacity;
				containerHeight = mdiContainer.InnerHeight - MdiChild.MinimizedHeight * row;
				double newLeft = MdiChild.MinimizedWidth * col;
				mdiChild.Position = new Point(newLeft, containerHeight);
			}

			// 3. Resize & arrange normal windows
			switch (value)
			{
				case MdiLayout.Cascade:
					{
						double newWidth = mdiContainer.ActualWidth * 0.58, // should be non-linear formula here
							newHeight = containerHeight * 0.67,
							windowOffset = 0;
						foreach (MdiChild mdiChild in normalWindows)
						{
							if (mdiChild.Resizable)
							{
								mdiChild.Width = newWidth;
								mdiChild.Height = newHeight;
							}
							mdiChild.Position = new Point(windowOffset, windowOffset);

							windowOffset += WindowOffset;
							if (windowOffset + mdiChild.Width > mdiContainer.ActualWidth)
								windowOffset = 0;
							if (windowOffset + mdiChild.Height > containerHeight)
								windowOffset = 0;
						}
					}
					break;
				case MdiLayout.TileHorizontal:
					// With no normal windows (all minimised) there is nothing to tile; this previously divided by zero.
					if (normalWindows.Count > 0)
						TileInColumns(normalWindows, (int)Math.Sqrt(normalWindows.Count), mdiContainer.ActualWidth, containerHeight);
					break;
				case MdiLayout.TileVertical:
					// With no normal windows (all minimised) there is nothing to tile; this previously divided by zero.
					if (normalWindows.Count > 0)
						TileInColumns(normalWindows, normalWindows.Count / (int)Math.Sqrt(normalWindows.Count), mdiContainer.ActualWidth, containerHeight);
					break;
			}
			mdiContainer.InvalidateSize();
			mdiContainer.MdiLayout = MdiLayout.ArrangeIcons;
		}

		/// <summary>
		/// Tiles the windows into the given number of columns, filling each column from the top.
		/// </summary>
		/// <param name="windows">The windows to tile, in display order. Must not be empty.</param>
		/// <param name="cols">The number of columns.</param>
		/// <param name="width">The total width available.</param>
		/// <param name="height">The total height available.</param>
		private static void TileInColumns(List<MdiChild> windows, int cols, double width, double height)
		{
			int rows = windows.Count / cols;

			List<int> windowsPerColumn = new List<int>();
			for (int i = 0; i < cols; i++)
			{
				if (windows.Count % cols > cols - i - 1)
					windowsPerColumn.Add(rows + 1);
				else
					windowsPerColumn.Add(rows);
			}

			double newWidth = width / cols,
				newHeight = height / windowsPerColumn[0],
				offsetTop = 0,
				offsetLeft = 0;

			for (int i = 0, col_index = 0, prev_count = 0; i < windows.Count; i++)
			{
				if (i >= prev_count + windowsPerColumn[col_index])
				{
					prev_count += windowsPerColumn[col_index++];
					offsetLeft += newWidth;
					offsetTop = 0;
					newHeight = height / windowsPerColumn[col_index];
				}

				MdiChild mdiChild = windows[i];
				if (mdiChild.Resizable)
				{
					mdiChild.Width = newWidth;
					mdiChild.Height = newHeight;
				}
				mdiChild.Position = new Point(offsetLeft, offsetTop);
				offsetTop += newHeight;
			}
		}

		/// <summary>
		/// Dependency property event once the focused mdi child has changed.
		/// </summary>
		/// <param name="sender">The sender.</param>
		/// <param name="e">The <see cref="System.Windows.DependencyPropertyChangedEventArgs"/> instance containing the event data.</param>
		private static void ActiveMdiChildValueChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
		{
			MdiContainer mdiContainer = (MdiContainer)sender;
			MdiChild newChild = (MdiChild)e.NewValue,
				oldChild = (MdiChild)e.OldValue;

			if (newChild == oldChild)
				return;

			if (newChild == null)
			{
				if (mdiContainer.MdiChildTitleChanged != null)
					mdiContainer.MdiChildTitleChanged(mdiContainer, new RoutedEventArgs());
				return;
			}

			if (oldChild != null &&  oldChild.WindowState == WindowState.Maximized)
				newChild.WindowState = WindowState.Maximized;

			int maxZindex = 0;
			for (int i = 0; i < mdiContainer.Children.Count; i++)
			{
				int zindex = Panel.GetZIndex(mdiContainer.Children[i]);
				if (zindex > maxZindex)
					maxZindex = zindex;
				if (mdiContainer.Children[i] != newChild)
					mdiContainer.Children[i].Focused = false;
				else
					newChild.Focused = true;
			}

			Panel.SetZIndex(newChild, maxZindex + 1);

			if (mdiContainer.MdiChildTitleChanged != null)
				mdiContainer.MdiChildTitleChanged(mdiContainer, new RoutedEventArgs());
		}

		/// <summary>
		/// Dependency property event once the MdiChild's Buttons property has changed.
		/// </summary>
		/// <param name="sender">The sender.</param>
		/// <param name="e">The <see cref="System.Windows.DependencyPropertyChangedEventArgs"/> instance containing the event data.</param>
		private static void ButtonsValueChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
		{
			MdiContainer mdiContainer = (MdiContainer)sender;
			Panel panel = (Panel)e.NewValue;

			mdiContainer._buttons.Child = panel;

            if (mdiContainer.MdiChildTitleChanged != null)
                mdiContainer.MdiChildTitleChanged(mdiContainer, new RoutedEventArgs());
		}

		#endregion

		#region Nested MdiChild comparerer

		internal class MdiChildComparer : IComparer<MdiChild>
		{
			#region IComparer<MdiChild> Members

			public int Compare(MdiChild x, MdiChild y)
			{
				return -1 * Canvas.GetZIndex(x).CompareTo(Canvas.GetZIndex(y));
			}

			#endregion
		}

		#endregion

		/// <summary>
		/// Occurs when a multiple-document interface (MDI) child form is activated or closed within an MDI application.
		/// </summary>
		public event RoutedEventHandler MdiChildTitleChanged;
	}
}