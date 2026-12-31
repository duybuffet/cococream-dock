# Code review: Cococream Dock (static review, never run on Windows)

Scope: src/CococreamDock (Interop, Services, Views, ViewModels, App.*), Core, install.ps1. All files <200 lines (max DockWindow.xaml.cs 196). Core lunar algo matches Ho Ngoc Duc reference line by line; Native structs/P/Invoke signatures (APPBARDATA x64 = 48B, MEMORYSTATUSEX, BITMAP, RECT, SIZE-by-value GetImage) verified OK. All sprite names referenced exist in assets/fluent.

## High
1. App.xaml.cs:32-33,55-60 second instance UNHIDES the taskbar of the first. Launch #2 (Start menu shortcut, autostart + manual, install.ps1 final Start-Process): mutex not owned -> Shutdown() -> OnExit -> Cleanup() -> TaskbarHider.Restore(_config) with config loaded from disk (TaskbarHiddenByUs=true) => taskbar shown + autohide reverted + flag=false saved to disk, while instance #1 runs. #1 re-hides visually within 1s but the crash-safety flag on disk is now false and autohide state is lost.
   Fix: check mutex FIRST (before Load); on `!first` set `_cleanedUp = true` (or `_config=null`) before Shutdown(); same guard in OnExit.
2. App.xaml:28-35 IconButton: RenderTransform ScaleTransform in Style Setter + Storyboard TargetProperty="RenderTransform.ScaleX". Setter value is shared/frozen by the sealed Style -> "Cannot animate 'ScaleX' on an immutable object instance" (or all icons scale together if not frozen). Thrown on first hover; swallowed by DispatcherUnhandledException(Handled=true) => no hover zoom, log spam.
   Fix: give Button a ControlTemplate with `<Grid RenderTransformOrigin="0.5,1"><Grid.RenderTransform><ScaleTransform x:Name="S"/></...>` and ControlTemplate.Triggers with Storyboard.TargetName="S" TargetProperty="ScaleX/ScaleY" (per-instance transform).
3. App.xaml.cs:35,41-45 startup failure leaves invisible zombie. DispatcherUnhandledException handler (Handled=true) is registered before `new DockWindow` and OnStartup runs on the dispatcher; any XAML/ctor/Start() exception (most likely thing on a never-run app) is swallowed; ShutdownMode=OnExplicitShutdown + held mutex => no window, no tray, process lives forever (taskbar hidden too if fault is after Hide()).
   Fix: try/catch around the OnStartup body -> Log + Cleanup() + Shutdown(1); in the dispatcher handler, if `_dock == null || !_dock.IsLoaded` do the same instead of Handled=true.
4. WindowTracker.cs:25-33 list includes windows it shouldn't: (a) "Program Manager" (Progman, visible, unowned, titled) -> explorer.exe always "running"; the pinned Explorer icon activates the desktop instead of opening a window; (b) own SettingsWindow (only DockWindow hwnd excluded) shows as a CococreamDock.exe icon.
   Fix: skip class "Progman"/"WorkerW" (GetClassName) and `pid == Environment.ProcessId`.

## Medium
5. App.xaml.cs:78-91 Cleanup(): TaskbarHider.Restore sits after `_settings.Close()/_dock.Close()` with only InvalidOperationException caught. Any other exception (e.g. from OnClosed/AppBar) skips Restore => taskbar stays hidden. Also UnhandledException handler calls Cleanup on a non-UI thread so Close() always throws and is skipped. Fix: Restore first (or in `finally`), then UI teardown.
6. WindowTracker.cs:10,56-60 PathCache keyed by pid only, never revalidated: pid reuse => wrong exe/icon/grouping; a transient OpenProcess failure caches null => that app's windows are hidden until cache hits 500. Fix: key by (pid, process start time) or expire entries every ~30s; don't cache null.
7. DockWindow.xaml.cs:90-107 / AppBar.cs: no Explorer-restart handling. After explorer.exe crash the appbar registration is lost (reserved area gone, maximized windows cover dock) and autohide state isn't re-applied (KeepHidden only re-hides). Fix: RegisterWindowMessage("TaskbarCreated") in WndProc -> `_appBar.Reset()` (_registered=false) + `ApplyConfig()`.
8. DockWindow.xaml.cs:101-105 after HideTaskbar toggled OFF, Place() reads SystemParameters.WorkArea immediately; explorer applies ABM_SETSTATE async => stale workarea, dock overlaps restored taskbar. Fix: handle WM_SETTINGCHANGE (SPI_SETWORKAREA) -> Place() (you already re-place on DISPLAYCHANGE/DPICHANGED).
9. SettingsWindow.xaml.cs:41,68-74 IconSize slider fires ValueChanged continuously: each tick = File.WriteAllText+Move, full ApplyConfig (Hide/SetAutoHide/ShowWindow, pets.Sync re-randomizes pet positions, Tick). Fix: apply on Slider thumb DragCompleted / debounce 250ms; don't Sync pets unless pet config changed.
10. DockWindow.xaml.cs:84-85 ApplyConfig calls TaskbarHider.Restore even if never hidden (every settings change): needless ShowWindow(SW_SHOWNA) on taskbars. Fix: only when `_config.TaskbarHiddenByUs`.
11. ShellIcons.cs:28 IShellItemImageFactory on a .lnk usually returns the icon WITH the shortcut-arrow overlay (verify on Windows). Pinned shortcuts / dropped .lnk would look badged. Fix: for .lnk, resolve target (AppActions.ShortcutTarget) and fetch the target's icon; fall back to the lnk.
12. SceneryView.cs:48-54 + AllowsTransparency: WPF layered windows are software-composited; full-window InvalidateVisual at 30fps (plus per-frame `new RotateTransform`/`RadialGradientBrush` allocations in effects) can cost noticeable CPU on 4K. Plan already notes it; consider default Animations=off for >1080p or 15fps when unfocused, and cache the Glow brush.
13. WeatherClient.cs:38-47 / WidgetsViewModel.cs:88: GetDouble()/GetInt32() on null/odd JSON throws InvalidOperationException/FormatException, not in the catch list => fire-and-forget task faults (only logged) and _weatherAt was already set so no retry for 20 min. Same for SettingsWindow.xaml.cs:109 (async void lambda -> swallowed by dispatcher). Fix: catch (Exception e) when (e is not OperationCanceledException) or add InvalidOperationException/FormatException/KeyNotFoundException.

## Low
14. DockWindow.xaml.cs:35,43 PetLayer.Sync() runs from first ApplyConfig before Show: ActualWidth=0 => all pets start at X~0 stacked. Call Sync after first layout (Loaded).
15. DockWindow.xaml.cs:121 fullscreen-app hide only works when appbar registered (ReserveSpace=true); with ReserveSpace=false the Topmost dock overlays games/video.
16. MediaViewModel.cs:55-83 out-of-order RefreshAsync completions can overwrite newer state (no sequence token); Attach() races on `_session` between WinRT threads. Add a version counter / lock. PlayPause/Next getters allocate a new RelayCommand per access (cache them).
17. ConfigStore.cs:27 UnauthorizedAccessException on Load not caught (crash at startup); `"Pinned": null` in JSON yields null list -> NRE. Catch it and normalize nulls after load.
18. AppActions.cs:43-45 WScript.Shell COM: CreateShortcut object not released (RCW GC'd later, fine) and runs on the UI thread per new pinned path (cached after). Low impact.
19. ShellIcons.cs:28 IShellItemImageFactory RCW never released (Marshal.ReleaseComObject) - minor handle churn only for first load.
20. Native.cs:58-59 GetWindowLongPtrW/SetWindowLongPtrW exist only in 64-bit user32; fine for win-x64/arm64 publish, would throw EntryPointNotFound if anyone builds x86.

## Security
No injection: Process.Start uses UseShellExecute with a path (no concatenated command line); explorer arg is a constant; Open-Meteo query uses EscapeDataString/invariant doubles over HTTPS; config written atomically via tmp+Move; pins limited to .exe/.lnk on drop. Pinned paths in config.json are trusted local input (anyone able to edit it already runs as the user). install.ps1: no secrets, HKCU only, no admin; BOM present (OK for PS 5.1). Minor: `Stop-Process -Force` skips app cleanup but the --restore-taskbar follow-up covers it (works only if old exe exists).

## Verified OK (no action)
Mutex name session-local; AppBar math (SM_CX/CY physical px under PerMonitorV2 manifest, height = (body+gap)*DpiScaleY matches window Top); ABM_NEW callback set only once; StartupRegistry quoting; SystemStats FILETIME math; DataTemplate click handlers in Window XAML; App-level styles with DynamicResource resolve against the Window (all users live in DockWindow tree); ProgressBar template parts; Pack URIs match Resource Link paths.

## Plan status
plan.md phase table still says phases 1-6 "Dang lam/Cho": stale vs code (all implemented, unverified on Windows). Update after fixes + first Windows smoke test.

## Unresolved questions
- Does WS_EX_NOACTIVATE window + Window.Activate() reliably give ContextMenu/Popup StaysOpen=false light-dismiss? Needs Windows test (right-click menu, pet popup; click outside).
- Does Progman really appear in EnumWindows filter result on Win11 22H2+? Confirm by logging Snapshot once.
- Win11: confirm SW_HIDE on Shell_TrayWnd + ABS_AUTOHIDE leaves Start/Win-key usable.
