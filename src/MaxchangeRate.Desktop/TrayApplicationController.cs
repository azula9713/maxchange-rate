using System.ComponentModel;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;

namespace MaxchangeRate.Desktop;

internal sealed class TrayApplicationController : IDisposable
{
    private readonly IClassicDesktopStyleApplicationLifetime desktop;
    private readonly RateTrayViewModel viewModel = new();
    private readonly NativeMenuItem rateItem = new();
    private readonly NativeMenuItem lastSyncedItem = new();
    private readonly NativeMenuItem errorItem = new();
    private readonly TrayIcon? trayIcon;
    private readonly MacStatusItemController? macStatusItem;

    public TrayApplicationController(IClassicDesktopStyleApplicationLifetime desktop)
    {
        this.desktop = desktop;

        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            macStatusItem = new MacStatusItemController(
                () => viewModel.RefreshCommand.Execute(null),
                () => viewModel.OpenSourceCommand.Execute(null),
                Quit);
        }
        else
        {
            trayIcon = new TrayIcon();
        }
    }

    public void Start()
    {
        viewModel.PropertyChanged += OnViewModelPropertyChanged;

        rateItem.IsEnabled = false;
        lastSyncedItem.IsEnabled = false;
        errorItem.IsEnabled = false;

        if (macStatusItem is not null)
        {
            macStatusItem.Start();
        }
        else if (trayIcon is not null)
        {
            trayIcon.Menu = new NativeMenu
            {
                Items =
                {
                    rateItem,
                    lastSyncedItem,
                    errorItem,
                    new NativeMenuItemSeparator(),
                    new NativeMenuItem
                    {
                        Header = "Refresh Now",
                        Command = viewModel.RefreshCommand
                    },
                    new NativeMenuItem
                    {
                        Header = "Open Sampath Exchange Rates",
                        Command = viewModel.OpenSourceCommand
                    },
                    new NativeMenuItemSeparator(),
                    new NativeMenuItem
                    {
                        Header = "Quit maxchange-rate",
                        Command = new RelayCommand(Quit)
                    }
                }
            };
            trayIcon.Icon = TrayIconFactory.CreateDefaultIcon();
            trayIcon.IsVisible = true;
        }

        UpdateTray();
        _ = viewModel.StartAsync();
    }

    public void Dispose()
    {
        viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        macStatusItem?.Dispose();
        trayIcon?.Dispose();
        viewModel.Dispose();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        Dispatcher.UIThread.Post(UpdateTray);
    }

    private void UpdateTray()
    {
        if (macStatusItem is not null)
        {
            macStatusItem.Update(
                viewModel.MenuBarTitle,
                viewModel.TooltipText,
                viewModel.RateHeader,
                viewModel.LastSyncedHeader,
                viewModel.HasError ? viewModel.ErrorHeader : null);
            return;
        }

        if (trayIcon is not null)
        {
            trayIcon.ToolTipText = viewModel.TooltipText;
            rateItem.Header = viewModel.RateHeader;
            lastSyncedItem.Header = viewModel.LastSyncedHeader;
            errorItem.Header = viewModel.ErrorHeader;
            errorItem.IsVisible = viewModel.HasError;
        }
    }

    private void Quit()
    {
        Dispose();
        desktop.Shutdown();
    }
}

internal sealed class MacStatusItemController : IDisposable
{
    private const double VariableLength = -1;
    private const int AccessoryActivationPolicy = 1;

    private static readonly ObjC.ActionCallback RefreshCallback = OnRefresh;
    private static readonly ObjC.ActionCallback OpenSourceCallback = OnOpenSource;
    private static readonly ObjC.ActionCallback QuitCallback = OnQuit;

    private static MacStatusItemController? current;
    private static IntPtr targetClass;

    private readonly Action refresh;
    private readonly Action openSource;
    private readonly Action quit;

    private IntPtr statusItem;
    private IntPtr button;
    private IntPtr rateItem;
    private IntPtr lastSyncedItem;
    private IntPtr errorItem;

    public MacStatusItemController(Action refresh, Action openSource, Action quit)
    {
        this.refresh = refresh;
        this.openSource = openSource;
        this.quit = quit;
    }

    public void Start()
    {
        current = this;
        SetAccessoryActivationPolicy();

        var statusBar = ObjC.SendIntPtr(ObjC.GetClass("NSStatusBar"), "systemStatusBar");
        statusItem = ObjC.SendIntPtrDouble(statusBar, "statusItemWithLength:", VariableLength);
        button = ObjC.SendIntPtr(statusItem, "button");

        var menu = ObjC.Create("NSMenu");
        rateItem = AddMenuItem(menu, "Sampath GBP T/T Buying: loading...", IntPtr.Zero, IntPtr.Zero, enabled: false);
        lastSyncedItem = AddMenuItem(menu, "Last synced: never", IntPtr.Zero, IntPtr.Zero, enabled: false);
        errorItem = AddMenuItem(menu, string.Empty, IntPtr.Zero, IntPtr.Zero, enabled: false);
        ObjC.SendVoidBool(errorItem, "setHidden:", true);
        ObjC.SendVoidIntPtr(menu, "addItem:", ObjC.SendIntPtr(ObjC.GetClass("NSMenuItem"), "separatorItem"));

        var target = ObjC.CreateRegisteredTarget();
        AddMenuItem(menu, "Refresh Now", ObjC.Selector("refresh:"), target);
        AddMenuItem(menu, "Open Sampath Exchange Rates", ObjC.Selector("openSource:"), target);
        ObjC.SendVoidIntPtr(menu, "addItem:", ObjC.SendIntPtr(ObjC.GetClass("NSMenuItem"), "separatorItem"));
        AddMenuItem(menu, "Quit maxchange-rate", ObjC.Selector("quit:"), target);

        ObjC.SendVoidIntPtr(statusItem, "setMenu:", menu);
        Update("£ ...", "Loading latest GBP rate...", "Sampath GBP T/T Buying: loading...", "Last synced: never", null);
    }

    public void Update(string title, string tooltip, string rateHeader, string lastSyncedHeader, string? errorHeader)
    {
        if (button == IntPtr.Zero)
        {
            return;
        }

        ObjC.SendVoidIntPtr(button, "setTitle:", ObjC.NSString(title));
        ObjC.SendVoidIntPtr(button, "setToolTip:", ObjC.NSString(tooltip));
        ObjC.SendVoidIntPtr(rateItem, "setTitle:", ObjC.NSString(rateHeader));
        ObjC.SendVoidIntPtr(lastSyncedItem, "setTitle:", ObjC.NSString(lastSyncedHeader));

        if (errorHeader is null)
        {
            ObjC.SendVoidBool(errorItem, "setHidden:", true);
        }
        else
        {
            ObjC.SendVoidIntPtr(errorItem, "setTitle:", ObjC.NSString(errorHeader));
            ObjC.SendVoidBool(errorItem, "setHidden:", false);
        }
    }

    public void Dispose()
    {
        if (statusItem != IntPtr.Zero)
        {
            var statusBar = ObjC.SendIntPtr(ObjC.GetClass("NSStatusBar"), "systemStatusBar");
            ObjC.SendVoidIntPtr(statusBar, "removeStatusItem:", statusItem);
            statusItem = IntPtr.Zero;
        }

        if (ReferenceEquals(current, this))
        {
            current = null;
        }
    }

    private static IntPtr AddMenuItem(IntPtr menu, string title, IntPtr action, IntPtr target, bool enabled = true)
    {
        var item = ObjC.SendIntPtr(ObjC.GetClass("NSMenuItem"), "alloc");
        item = ObjC.SendIntPtrIntPtrIntPtrIntPtr(
            item,
            "initWithTitle:action:keyEquivalent:",
            ObjC.NSString(title),
            action,
            ObjC.NSString(string.Empty));

        ObjC.SendVoidBool(item, "setEnabled:", enabled);

        if (target != IntPtr.Zero)
        {
            ObjC.SendVoidIntPtr(item, "setTarget:", target);
        }

        ObjC.SendVoidIntPtr(menu, "addItem:", item);
        return item;
    }

    private static void SetAccessoryActivationPolicy()
    {
        var app = ObjC.SendIntPtr(ObjC.GetClass("NSApplication"), "sharedApplication");
        ObjC.SendVoidNInt(app, "setActivationPolicy:", AccessoryActivationPolicy);
    }

    private static void OnRefresh(IntPtr self, IntPtr command, IntPtr sender)
    {
        current?.refresh();
    }

    private static void OnOpenSource(IntPtr self, IntPtr command, IntPtr sender)
    {
        current?.openSource();
    }

    private static void OnQuit(IntPtr self, IntPtr command, IntPtr sender)
    {
        current?.quit();
    }

    private static class ObjC
    {
        private const string ObjCLibrary = "/usr/lib/libobjc.A.dylib";

        public delegate void ActionCallback(IntPtr self, IntPtr command, IntPtr sender);

        public static IntPtr GetClass(string name)
        {
            return objc_getClass(name);
        }

        public static IntPtr Selector(string name)
        {
            return sel_registerName(name);
        }

        public static IntPtr NSString(string value)
        {
            return SendIntPtrString(GetClass("NSString"), "stringWithUTF8String:", value);
        }

        public static IntPtr Create(string className)
        {
            var allocated = SendIntPtr(GetClass(className), "alloc");
            return SendIntPtr(allocated, "init");
        }

        public static IntPtr CreateRegisteredTarget()
        {
            if (targetClass == IntPtr.Zero)
            {
                var baseClass = GetClass("NSObject");
                targetClass = objc_allocateClassPair(baseClass, "MaxchangeRateMenuTarget", 0);

                class_addMethod(targetClass, Selector("refresh:"), Marshal.GetFunctionPointerForDelegate(RefreshCallback), "v@:@");
                class_addMethod(targetClass, Selector("openSource:"), Marshal.GetFunctionPointerForDelegate(OpenSourceCallback), "v@:@");
                class_addMethod(targetClass, Selector("quit:"), Marshal.GetFunctionPointerForDelegate(QuitCallback), "v@:@");
                objc_registerClassPair(targetClass);
            }

            var allocated = SendIntPtr(targetClass, "alloc");
            return SendIntPtr(allocated, "init");
        }

        public static IntPtr SendIntPtr(IntPtr receiver, string selector)
        {
            return objc_msgSend_IntPtr(receiver, Selector(selector));
        }

        public static IntPtr SendIntPtrDouble(IntPtr receiver, string selector, double value)
        {
            return objc_msgSend_IntPtr_Double(receiver, Selector(selector), value);
        }

        public static IntPtr SendIntPtrString(IntPtr receiver, string selector, string value)
        {
            return objc_msgSend_IntPtr_String(receiver, Selector(selector), value);
        }

        public static IntPtr SendIntPtrIntPtrIntPtrIntPtr(IntPtr receiver, string selector, IntPtr first, IntPtr second, IntPtr third)
        {
            return objc_msgSend_IntPtr_IntPtr_IntPtr_IntPtr(receiver, Selector(selector), first, second, third);
        }

        public static void SendVoidBool(IntPtr receiver, string selector, bool value)
        {
            objc_msgSend_Void_Bool(receiver, Selector(selector), value);
        }

        public static void SendVoidIntPtr(IntPtr receiver, string selector, IntPtr value)
        {
            objc_msgSend_Void_IntPtr(receiver, Selector(selector), value);
        }

        public static void SendVoidNInt(IntPtr receiver, string selector, nint value)
        {
            objc_msgSend_Void_NInt(receiver, Selector(selector), value);
        }

        [DllImport(ObjCLibrary)]
        private static extern IntPtr objc_getClass(string name);

        [DllImport(ObjCLibrary)]
        private static extern IntPtr sel_registerName(string name);

        [DllImport(ObjCLibrary)]
        private static extern IntPtr objc_allocateClassPair(IntPtr superclass, string name, nuint extraBytes);

        [DllImport(ObjCLibrary)]
        private static extern void objc_registerClassPair(IntPtr cls);

        [DllImport(ObjCLibrary)]
        private static extern bool class_addMethod(IntPtr cls, IntPtr name, IntPtr implementation, string types);

        [DllImport(ObjCLibrary, EntryPoint = "objc_msgSend")]
        private static extern IntPtr objc_msgSend_IntPtr(IntPtr receiver, IntPtr selector);

        [DllImport(ObjCLibrary, EntryPoint = "objc_msgSend")]
        private static extern IntPtr objc_msgSend_IntPtr_Double(IntPtr receiver, IntPtr selector, double value);

        [DllImport(ObjCLibrary, EntryPoint = "objc_msgSend")]
        private static extern IntPtr objc_msgSend_IntPtr_String(
            IntPtr receiver,
            IntPtr selector,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string value);

        [DllImport(ObjCLibrary, EntryPoint = "objc_msgSend")]
        private static extern IntPtr objc_msgSend_IntPtr_IntPtr_IntPtr_IntPtr(
            IntPtr receiver,
            IntPtr selector,
            IntPtr first,
            IntPtr second,
            IntPtr third);

        [DllImport(ObjCLibrary, EntryPoint = "objc_msgSend")]
        private static extern void objc_msgSend_Void_Bool(IntPtr receiver, IntPtr selector, bool value);

        [DllImport(ObjCLibrary, EntryPoint = "objc_msgSend")]
        private static extern void objc_msgSend_Void_IntPtr(IntPtr receiver, IntPtr selector, IntPtr value);

        [DllImport(ObjCLibrary, EntryPoint = "objc_msgSend")]
        private static extern void objc_msgSend_Void_NInt(IntPtr receiver, IntPtr selector, nint value);
    }
}
