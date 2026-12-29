# Changelog

All notable changes to Cocos2D-Mono are recorded here. This file was introduced with
2.5.10; earlier releases are described in their GitHub release notes / git history.
The project follows [Semantic Versioning](https://semver.org/) where practical.

## Unreleased

### ⚠️ Upgrading

- **Colour cascades without opacity cascading.** A node with `CascadeColorEnabled` on now passes
  its colour to its children even when `CascadeOpacityEnabled` is off, so tinting the node tints
  them too. They used to keep their own colour. A game that relied on that can turn
  `CascadeColorEnabled` off on the node.
- **Colour layers follow a parent's cascaded colour and opacity.** A `CCLayerColor` or
  `CCLayerGradient` under a node with `CascadeColorEnabled` or `CascadeOpacityEnabled` on now
  draws the colour and opacity it gets from that node, as sprites do, so fading or tinting the
  node fades or tints the layer as well. It used to keep its own colour and opacity. A gradient
  takes the tint on both of its colours. Menus and menu items cascade by default: `CCMenu`,
  `CCMenuItemLabel`, `CCMenuItemSprite` and `CCMenuItemToggle` turn both cascades on, so a colour
  layer added to one of them, as a background for instance, now fades and tints with it. To keep
  a layer's own colour and opacity, add it to the cascading node's parent instead, behind the
  node. Turning cascading off on the node also works, but on a menu it stops a fade or tint from
  reaching the menu's items too.
- **Atlas labels and tile maps follow a parent's cascaded colour and opacity.** A `CCLabelAtlas`
  or `CCTileMapAtlas` under a node with `CascadeColorEnabled` or `CascadeOpacityEnabled` on now
  draws the colour and opacity it gets from that node, as sprites do. It used to keep its own
  colour and opacity. Menu items cascade both by default, so the label of a `CCMenuItemAtlasFont`,
  or a `CCLabelAtlas` given to a `CCMenuItemLabel`, now takes the item's `Color`, and fades and
  tints with the menu. To give such a label its own colour, set the colour on the label instead
  of on the item. A game's own `CCAtlasNode` subclass gets the displayed colour and opacity on
  every quad when such a parent changes them. To keep quads of different colours, override
  `UpdateDisplayedColor` and `UpdateDisplayedOpacity`, call the base method, then build the quads
  again, with `UpdateAtlasValues` for instance.
- **Building for iOS or Mac Catalyst with Xcode 27 needs UIKit's scene life cycle.** UIKit stops
  an app built with the Xcode 27 SDK as it launches on iOS 27 or macOS 27, unless the app uses
  scenes, and MonoGame makes its window without one. Make your `Program` class the scene delegate
  as well as the app delegate: implement `IUIWindowSceneDelegate`, and from `GetConfiguration`
  return a scene configuration whose `DelegateType` is your class, for the application role only,
  so that an external display's scene can't take the game's one window. In `WillConnect`, for
  that role, make the game once, set its window's `WindowScene` to the scene, and run it. When the
  scene connects again later, set `WindowScene` and call `MakeKeyAndVisible` instead. Add an empty
  `UIApplicationSceneManifest` to `Info.plist` as well. The test app's `Program.cs` shows how.
  Don't give the class a `Window` property: both interfaces declare one, which .NET for iOS can't
  register for both, so the app fails to build for a device and aborts in the simulator.
  `CCTextFieldTTF`'s keyboard dialog works in such apps from this release on. Apple requires
  scenes only of apps built with the Xcode 27 SDK, so apps built with Xcode 26 launch without
  the change. Leave Mac Catalyst heads on their old app delegate for now, with no scene
  manifest, and build them with Xcode 26: in a scene, MonoGame's window keeps the size of the
  Mac's screen instead of the scene's. If a Mac Catalyst head shares `Program.cs` with an iOS
  head, keep the whole old app delegate, `FinishedLaunching` included, under `#if MACCATALYST`.
- **`CCDirector.ResumeFromBackground` is obsolete.** It now does the same as `Resume`, so call
  `Resume` instead in your `AppDelegate`'s `ApplicationWillEnterForeground`, as the project
  templates do from this release on. Until then the call gets an obsolete warning (CS0618), and
  3.0 removes the method. It no longer enters the running scene again, so if a scene or layer
  counted on its `OnEnter` running when the game comes back, move that code to
  `ApplicationWillEnterForeground`.
- **Layer and label subclasses run their `Init` override once.** A subclass of `CCLayerColor`
  or `CCLayerGradient`, or of `CCLabelTTF` through its constructor with no arguments, ran it
  twice, so whatever the override added, it added twice, one copy on top of the other. Now
  there's one copy, which changes what a game shows where the two copies showed through each
  other, as semi-transparent sprites do. A subclass of `CCLayerRGBA` now also keeps the colour,
  opacity and cascading that its `Init` sets, where they went back to opaque white and cascading
  off, so one that turns colour cascading on in `Init` now tints its children. Code that worked
  around either, such as a check that `Init` has already run, can go.
- **A `CCControlStepper` is as wide as its two buttons.** Its width was the minus sprite's width
  plus the plus sprite's height, so unless the plus sprite was square, its `ContentSize` didn't
  match its buttons, and they weren't centred on its position. Now it's as wide as both and as
  tall as the taller one, with both centred on its position. With 41 × 32 point sprites, as
  in the test app, the stepper gets 9 points wider, and at the same position its buttons are
  drawn 4.5 points further left. With scaled sprites, the layout and the stepper's size now use
  the size they're drawn at, so the buttons no longer overlap or leave a gap. A layout that
  places things by a stepper's `ContentSize` moves with it, and code that made up for the old
  size or offset can go. Unscaled square sprites of the same height are drawn as before.

### Added

- `CCDrawManager.RestoreFramebufferAfterReadBack()`, for a game that reads a texture's pixels
  back itself, as with `Texture2D.GetData`. On iOS, Mac Catalyst and tvOS, call it afterwards,
  or nothing more is drawn until the render target changes. Do that outside a
  `CCRenderTexture`'s `Begin` and `End`: binding a render texture again clears it, unless it was
  made with `RenderTargetUsage.PreserveContents`. On other platforms it does nothing. The engine
  calls it after its own read-backs.

### Deprecated

- `CCDirector.ResumeFromBackground` is obsolete and will be removed in 3.0. It now does the same
  as `Resume`, so call that instead.

### Fixed

- An iOS game that references the `Cocos2D-Mono` package, but not `MonoGame.Framework.iOS`,
  links. MonoGame's iOS package adds the CoreAudio and AudioToolbox frameworks to the native
  link and sets `MonoGamePlatform` to `iOS`, but only for projects that referenced it
  themselves, so the link stopped on undefined audio symbols. The engine now passes those
  settings on. A game on `Cocos2D-Mono.Core` still references `MonoGame.Framework.iOS` itself,
  as the templates do.
- A `CCMenuItemToggle` shows the states added after it was made, with `AddSubItem` or straight
  into `SubItems`. They never became the toggle's children, so whenever one was selected the
  toggle showed nothing. The toggle now also grows to fit each new state and puts it in the
  centre, as it does with the states it's made with, and the states it already had keep their
  places relative to the centre. `AddSubItem` throws `ArgumentException` for an item that's
  another node's child, since a node can be the child of only one.
- `CCMenuItemToggle.Create` draws its item over the toggle. It left the item at the toggle's
  corner, so a label, font or sprite item was drawn half its size below and to the left of
  where the toggle takes taps.
- A `CCMenuItemToggle` made with no items selects the first state added to it with
  `AddSubItem`, so it shows that state, and taps go on from there. It selected none and showed
  nothing, and activating it threw `ArgumentOutOfRangeException` for most numbers of states:
  made with a selector, the toggle starts at index `int.MaxValue`, and adding 1 wrapped round to
  a negative index.
- A `CCControlButton` made with a title or a background has just those two children. Its
  constructors set the button up twice, and the empty label and sprite from the first time
  stayed on it, hidden. Setting a button up again with `InitWithLabelAndBackgroundSprite` also
  takes its old title and background off now. If it's given the same title or background again,
  that node stays on once, with its actions, where it used to be added a second time.
- A `CCControlColourPicker` builds its sprite sheet and its two pickers once. Its constructor
  built them a second time, and `Create` a third. The earlier copies stayed in the scene, drawn
  under the last one, and their pickers stayed registered for touches.
- A tap on the right part of a `CCControlStepper`'s "+" button steps up. The stepper takes only
  the touches inside its box, and its width was the minus sprite's width plus the plus sprite's
  height. So with a plus sprite wider than it is tall, those taps did nothing, and with one
  taller than it is wide, taps to the right of "+" stepped up. A plus sprite taller than the
  minus sprite also hung below the box, so taps on its bottom did nothing, and scaled sprites
  were placed by their unscaled size, so taps near their edges went to the wrong button or to
  none. The stepper is now as wide as both buttons and as tall as the taller one, at the size
  they're drawn, with both centred in it.
- A new `CCScrollView` or `CCTableView` has one child, its container. Each was set up more
  than once as it was made, and each time added a container, so the earlier ones stayed on it,
  empty: one on a scroll view and two on a table view. A scroll view made with no arguments
  also runs `Init` once now, so a subclass's `Init` override no longer runs twice. Setting a
  view up again, with `Init` or a table view's `InitWithViewSize`, now takes its old container
  off, with what's in it. The old container used to stay on, and its content showed but didn't
  scroll. A subclass that passes a size to the base constructor is set up again after its
  `Init` override runs, so content that the override adds goes too; add it in the subclass's
  constructor instead. If `InitWithViewSize` is given the view's own container, the container
  stays on once, with its actions, where it used to be added a second time. A table view set up
  again with `InitWithViewSize` also takes out the cells it was showing, telling its delegate
  with `TableCellWillRecycle` first, as `ReloadData` does. Given its own container, it used to
  leave them in it, and the next `ReloadData` laid out a second set over them.
- A subclass of `CCLayerColor` or `CCLayerGradient`, or of `CCLabelTTF` through its constructor
  with no arguments, runs its `Init` override once. `CCLayer`'s and `CCSprite`'s constructors
  run `Init`, and `CCLayerColor`'s and `CCLabelTTF`'s ran it again, so a subclass that adds its
  content in `Init`, as layers ported from cocos2d-x do, got two copies of it, one drawn on top
  of the other. A subclass of `CCLayerRGBA` also keeps the colour, opacity and cascading that
  its `Init` sets: `CCLayerRGBA`'s constructor set them back to opaque white and cascading off
  after `Init` had run.
- A node with colour cascading on passes its colour to its children whether opacity cascading is
  on or not. `CCNode` and `CCLayerRGBA` passed it on only when `CascadeOpacityEnabled` was true
  as well, so setting such a node's `Color`, or tinting it with an action such as `CCTintTo`,
  left its children as they were.
- A `CCLayerColor` or `CCLayerGradient` draws the colour and opacity that a parent with
  cascading on passes to it. Its `DisplayedColor` and `DisplayedOpacity` changed, but it went on
  drawing its own colour, so fading out a popup that cascades its opacity left the popup's dimmed
  backdrop in place. A gradient takes the parent's tint on both of its colours, and the fade on
  both of its opacities.
- A `CCLabelAtlas` or `CCTileMapAtlas` draws the colour and opacity that a parent with cascading
  on passes to it. Its `DisplayedColor` and `DisplayedOpacity` changed, but it went on drawing its
  own colour, so fading or tinting a menu left an atlas label in it as it was. It also keeps its
  parent's tint when its own `Opacity` changes, as a sprite does.
- A `CCTileMapAtlas` released with `ReleaseMap` takes a new `Color` or `Opacity`. Both setters
  built every tile's quad again from the map that `ReleaseMap` drops, so they threw
  `NullReferenceException`, and fading or tinting the map with an action such as `CCFadeTo` or
  `CCTintTo` did too.
- On iOS, Mac Catalyst and tvOS, `CCTextFieldTTF`'s keyboard dialog opens in apps that use the
  UIKit scene life cycle, which apps built with Xcode 27 have to. The dialog came from MonoGame's
  `KeyboardInput.Show`, which shows a `UIAlertView`, and UIKit refuses that in such apps, so it
  didn't open. The engine now shows the dialog itself, with a `UIAlertController`, so MonoGame's
  `KeyboardInput.IsVisible` doesn't say when it's open on these platforms.
- `CCDirector.ResumeFromBackground` no longer enters the running scene again. Games made from
  the project templates call it each time they become active: on mobile when they come back
  from the background, and on desktop when their window gets focus back. Each time, every node
  in the scene ran `OnEnter` again, with no `OnExit`. So a node with `KeyboardEnabled` or
  `KeypadEnabled` got each key press one more time, game pad handlers piled up and kept nodes
  alive after they left the scene, code in `OnEnter` overrides ran again, and nodes the game had
  paused started running.
- On iOS, Mac Catalyst and tvOS, the game keeps drawing after it saves a texture or a render
  texture, or loads a TGA map, as a `CCTileMapAtlas` does. Reading a texture's pixels back left
  OpenGL ES drawing to framebuffer 0, which isn't the screen on these platforms, while MonoGame
  believed that the screen's framebuffer was still bound. So nothing more was drawn, or a debug
  build of MonoGame threw `MonoGameGLException`, until the render target changed, as when a
  `CCRenderTexture` begins or ends. A game that reads pixels back itself can now call
  `CCDrawManager.RestoreFramebufferAfterReadBack` afterwards, as Added describes.
- On DesktopGL, `CCTextFieldTTF` shows what the player types: digits, punctuation and the
  numeric keypad, on any keyboard layout, in the order the keys were pressed, and a held key
  repeats. It now takes the characters from the game window's `TextInput` event. It used to turn
  the code of each key held down into a character itself, which was right only for letters and
  space on a US layout. So it ignored the digit keys, typed letters for the numeric keypad, lost a
  key pressed while another was held, and took the keys pressed in one frame in key-code order.
  Backspace and Delete still remove the last character, and Enter, Tab and Escape still change
  nothing. The field leaves out a character that its font has no glyph for, such as an accented
  letter in the project templates' fonts, which cover only ASCII: the label can't draw its text
  with it, and would go on showing its old text. `HandleKeyboardInput`, which the field calls
  once a frame while it's being edited, applies those characters instead of reading the keyboard.
- `CCFocusManager` keeps up with which item has the focus. Removing the item with the focus
  takes the focus from it at once, so `ItemWithFocus` no longer returns it, and an item added
  afterwards with the focus keeps it. So a menu given the focus before it enters a scene keeps
  its first item's focus, even if a menu with a focused item has just left. The manager also
  counts focus given to an item directly, as `CCMenu.HasFocus` gives it to the menu's first item,
  when the item that the manager last gave the focus to no longer has it: `ItemWithFocus`
  returns that item, and the next move starts from it, where `FocusNextItem` used to focus the
  same item again.

### Documentation

- The README says what a Mac Catalyst or tvOS game built from source adds to its own project: a
  reference to the MonoGame fork's assembly, and Apple's OpenAL framework for the native link. A
  MonoGame platform package would bring both, but these two targets use the fork's assembly
  instead of a package.

### Changed (internal)

- CI builds the MonoGame fork for its Mac Catalyst and tvOS jobs with the same .NET SDK as the
  engine. The macOS runner image added .NET 11, and the fork, which has no `global.json`, built
  with that instead of SDK 10, which those jobs install their workloads for, so they failed.
- `CCControlUtils.CCRectUnion`, the internal helper that buttons, sliders and steppers use to
  size themselves, returns the union's correct origin. It put the largest x where the smallest
  y belongs, but its callers read only the size, so nothing a game sees changes.
- The test app's bug scenes open again. Each crashed as it opened: their Back menu kept the
  `null` that ends the list of items in the cocos2d-x original, and `CCMenu` failed on it. Bug
  458's scene also passed itself to a menu item as its disabled image, which made the layer a
  child of its own menu. The bug, orientation and table view scenes and the third scene test
  layer build their content once: they called `Init` again after `CCLayer`'s constructor had
  run it. Bug 350's scene shows its image.

## 2.10.0 - 2026-12-04

A month of fixes, on MonoGame 3.8.6.1. `CCLabel` on Linux and macOS draws text at the size and
spacing that Windows uses, and every platform now draws all of each glyph, without the stray
dots, faint edges and cut-off accents that some glyphs had. Loading textures and content on
another thread, and `CCTask`'s callbacks, no longer race the game thread, and nodes, scenes and
textures that nothing uses can now be freed. Scroll views clip their content, colour and
opacity set through a `CCNode` reach layers and labels, and Box2D, animation plists, the focus
manager, text fields, tile maps and controls each get fixes.

### ⚠️ Upgrading

Bump the package reference to 2.10.0. No public API went away since 2.9.1, and code built
against 2.9.1 still runs. The engine's one new nullable annotation, `b2Contact.Create`
returning `b2Contact?`, stops nothing compiling unless the build treats nullable warnings as
errors. The move to MonoGame 3.8.6.1 asks more of a game that references MonoGame itself, as
below. These changes can affect a game:

- **Scroll views clip their content.** A `CCScrollView` or `CCTableView` now draws only what's
  inside its view, as its `ClippingToBounds` property always said it did. A game that relied
  on content drawing outside the view can set `ClippingToBounds` to false.
- **Labels on Linux and macOS are about twice as tall.** `CCLabel` now draws text there at the
  size Windows does, taking the font size in points as Windows always has. A game that chose
  its label sizes on Linux or macOS may want smaller ones.
- **The garbage collector no longer cleans up nodes.** `CCNode` had a finalizer that called
  `Cleanup` when the collector collected a node. The engine still cleans up a node removed from
  its parent, unless `cleanup` is false, and a scene that the director replaces or pops, with
  all their children. If a `Cleanup` override releases something, call `Cleanup` or `Dispose`
  before dropping such a node any other way.
- **MonoGame 3.8.6.1.** The packages now need MonoGame 3.8.6.1 or later, instead of 3.8.5.
  - A game that references a MonoGame package itself, such as `MonoGame.Framework.DesktopGL`
    or `MonoGame.Content.Builder.Task`, must move it to 3.8.6.1 too. With an older one, NuGet
    stops the restore with error NU1605, a package downgrade.
  - Move the MGCB tools in the game's `.config/dotnet-tools.json` to 3.8.6.1 as well, so its
    content builds with the same MonoGame. MGCB 3.8.6.1 can't import TIFF images, although its
    texture importer still lists `.tif` and `.tiff`, so convert any to PNG first.
  - On WindowsDX, MonoGame no longer brings in `SharpDX.Mathematics`. A game that uses its
    types, such as `SharpDX.Color4`, must reference that package itself. Earlier versions of
    Cocos2D-Mono draw WindowsDX labels with it too. So a WindowsDX game that stays on one of
    them and moves to MonoGame 3.8.6 or later must reference the package as well, or its
    labels can't load. MonoGame 3.8.5.1 and earlier still bring it in.
- **Mac Catalyst and tvOS from source:** our MonoGame fork is now on MonoGame 3.8.6.1, at a new
  commit. Check the fork out again at the commit that `MONOGAME_FORK_REF` names in
  `.github/workflows/build.yml`, and rebuild its Mac Catalyst or tvOS project.
- **Some fixes change what existing code does.** Check code that worked around the old
  behaviour:
  - Colour and opacity set through a `CCNode` reference, as `CCColorBlendAnimation` sets them,
    now change a layer or a label.
  - `CCTask.RunOnScheduler`, `CCTask.RunAsync`'s callback and `CCTextureCache.AddImageAsync`'s
    callbacks run at the end of the next update, a frame or two sooner than before. `CCTask`'s
    don't wait while the scheduler's targets are paused.
  - `CCFocusManager.MenuScrollDelay` is 250 by default instead of 50, and holding a d-pad
    button moves the focus once every `MenuScrollDelay` milliseconds of game time.
  - `b2Contact`'s public constructor throws `ArgumentException` for two edge or chain shapes.

### Changed

- **MonoGame 3.8.5 → 3.8.6.1.** MonoGame's fixes in
  [3.8.6](https://github.com/MonoGame/MonoGame/releases/tag/v3.8.6) and
  [3.8.6.1](https://github.com/MonoGame/MonoGame/releases/tag/v3.8.6.1) come with it. Among them:
  - On DesktopGL, clearing the screen or a render texture clears all of it, even while a
    scissor rectangle is set, as XNA did.
  - A disposed render target, such as the one behind a `CCRenderTexture`, can be
    garbage-collected. MonoGame's graphics device could keep a reference to it.
  - On WindowsDX, MonoGame no longer depends on old .NET Core 2 packages, such as
    `System.Net.Http` 4.3.4, and it moves to SharpDX 4.2.0.

### Fixed

- Colour and opacity set through a `CCNode` reference now reach a layer, such as a
  `CCLayerColor`, `CCLayerGradient`, `CCMenu`, `CCLayerMultiplex` or `CCControl`.
  `CCLayerRGBA` declared its own colour and opacity members instead of overriding `CCNode`'s,
  so such a call changed values that the layer doesn't draw from. `CCColorBlendAnimation` sets
  its target's colour that way, so it didn't change a layer either.
- Colour and opacity set through a `CCNode` reference now reach a `CCLabelBMFont`'s characters,
  and so a `CCLabel`'s. The label declared its own colour and opacity members instead of
  overriding `CCNode`'s, so such a call skipped the code that passes them on to the characters.
  `CCColorBlendAnimation` didn't recolour a label either.
- `PlistDocument.LoadFromXmlFile` reads a binary plist from a stream that returns fewer bytes
  than asked for. It read the 8-byte header with a single `Read`, so after a short read it took
  the plist for XML and threw `XmlException`. Only a custom seekable stream could do that: file
  and memory streams return the whole header, and a stream that can't seek is copied into
  memory first. So loading content wasn't affected.
- A new `CCScrollView` or `CCTableView` clips its content to its view. Creating one set
  `ClippingToBounds` to true without turning clipping on, so the view drew all of its content,
  including cells scrolled out of it. A drag that started on one of those cells did nothing,
  because a scroll view only takes touches inside its view.
- `CCTextureCache.RemoveUnusedTextures`, `CCSpriteFrameCache.RemoveUnusedSpriteFrames` and
  `CCSpriteSheetCache.RemoveUnused` remove every entry that nothing else uses. Each kept the
  last entry it looked at, whether anything used it or not, so the newest texture, frame or
  sheet was never removed. A scene's own assets are usually the newest, so purging after
  leaving a scene didn't free them.
- A node whose actions and scheduled selectors have stopped can be garbage-collected, and its
  scene with it. `CCScheduler` and `CCActionManager` copied their targets into static arrays
  on each update and never emptied them, so the last nodes to run an action or a scheduled
  selector stayed reachable until later updates overwrote their slots. A `CCActionManager`
  dropped with actions still running kept its targets alive the same way.
- Scheduling selectors on many nodes at once no longer makes `CCDirector.Update` throw
  `ArgumentException`. `CCScheduler` copies its timers' targets into an array that grew by
  doubling only once, so a frame with more than twice as many targets as the array had slots
  threw: more than 256 at first. `CCScheduler.UnscheduleAll` and
  `CCActionManager.RemoveAllActions` grew their arrays the same way, and threw for that many
  targets too.
- Dropping a `CCActionManager` that still has actions no longer makes other managers skip
  some nodes' actions for a frame. When the garbage collector finalized the dropped manager,
  its finalizer called `RemoveAllActions` on the finalizer thread. That copies into the static
  array that every manager's update walks, then empties it. `CCActionManager` no longer has a
  finalizer: all it did was remove references between objects that were already unreachable.
  The director's manager is dropped only when a game replaces it, through
  `CCDirector.ActionManager` or by calling `CCDirector.Init` again.
- Loading textures with `CCTextureCache.AddImageAsync` no longer races the game thread.
  - The loading thread scheduled each load's callback itself, while the game thread's update
    walked the same timers without a lock, so a callback could be lost. Callbacks now run on
    the game thread at the end of the next update, a frame sooner than before.
  - Only `AddImage` took the cache's lock, so looking up, removing or purging textures during
    a load raced the loading thread's writes. Every method that reads or changes the cache
    now takes it.
  - A load requested just as the loading thread finished could wait forever, along with
    every load after it.
- `CCLabel` draws all of its text on Linux and macOS, at the size and spacing that Windows uses.
  - The font size was taken in pixels, where Windows takes points, and each glyph was then
    drawn at 68% of it. So text was about half as tall as on Windows, but spaced for its full
    size, with wide gaps between the letters.
  - Full stops, commas, hyphens and underscores disappeared, and accents above capitals were
    cut off. A glyph that reaches above the font's ascent, like a stacked accent, is now drawn
    whole too.
  - Lines were spaced by the height of a capital rather than by the font's line spacing, so
    the lines of a label were less than half as far apart as on Windows.
  - A label with a character that doesn't advance, such as a combining accent, threw
    `KeyNotFoundException`. A combining accent is now drawn over the letter before it.
- A space in a `CCLabel` no longer draws a faint dot just below the line, on any platform. A
  glyph with no pixels, like a space, was given a pixel of the label atlas, copied from the
  glyph before it. After some glyphs that pixel wasn't transparent: in Arial, after an "l". Now
  a glyph with no pixels takes no room in the atlas and draws nothing, as a space in a `.fnt`
  file does.
- `CCLabel` no longer draws a faint line along the edge of some glyphs. The label atlas held its
  glyphs edge to edge, and its texture is filtered linearly, so a glyph drawn between pixels, as
  any glyph of odd width is, took in the edge of the glyph beside it. Now each glyph has a
  transparent pixel all around it.
  - Glyphs used to be shifted to hide that line: by under a fiftieth of a pixel on Windows,
    Linux and macOS, and by over half a pixel on Android, which cut off about half of each
    glyph's first column. On iOS, Mac Catalyst and tvOS, each glyph was drawn a pixel narrower
    than it is, which cut a pixel's width off its edges, and was usually blurred by a shift of
    up to half a pixel. Glyphs aren't shifted or trimmed on any platform now.
  - Each glyph takes two more pixels of the atlas each way, so the atlas holds fewer glyphs
    before it fills up and starts again. To make it bigger, call
    `CCLabel.SetTTFAtlasTextureSize` before the first label. On iOS, Mac Catalyst and tvOS, use
    powers of two up to 2048, such as 2048 × 2048.
- `CCLabel` draws all of each glyph with DesktopGL on Windows. It looked for a glyph's pixels
  only in the box that GDI+ lays the glyph out in, and GDI+ draws some glyphs past that box.
  - Anything above the top of the line was cut off, such as the acute on Ǻ. In small text,
    GDI+ draws some fonts' accents there too, such as Courier New's and Gabriola's.
  - Combining accents lost their left or right edge, or all of themselves: in Verdana, the
    combining acute and grave accents drew nothing.
- `CCLabel` draws all of each glyph with WindowsDX too. It looked for a glyph's pixels only in
  the box that DirectWrite lays the glyph out in, which is as wide as the glyph's advance and
  as tall as its line, with 2 pixels to spare each way. DirectWrite draws some glyphs past
  that box.
  - Glyphs that reach past their advance lost an edge, in many fonts. At 56 points, Times New
    Roman's f lost 7 pixels of its hook, and Segoe UI's j lost 6 pixels of its tail.
  - Combining accents don't advance, so they lost most or all of themselves. In Arial, Times
    New Roman and Segoe UI, the combining acute and grave accents drew nothing, or a single
    pixel.
  - In small text, DirectWrite hints some accents above the top of the line, and they lost
    their top, as over Arial's capitals at 8 points.
- `CCTask.RunOnScheduler`, and the completion callback that `CCTask.RunAsync` takes, no longer
  race the game thread when they're used from another thread, as they're meant to be. Each
  scheduled a timer from the calling thread, while the game thread's update walked the same
  timers without a lock, so the action could be lost.
  - They now go through a queue that the game thread runs at the end of its next update, a frame
    sooner than the timer did. Called during an update, the action runs at the end of that
    update, two frames sooner than before.
  - Unlike the timer, the action doesn't wait while the scheduler's targets are paused, as
    `CCScheduler.PauseAllTargets` pauses them.
  - A `CCTextFieldTTF` on Android, iOS and Windows (DirectX) scheduled the end of its editing
    from the keyboard's thread the same way. It now schedules it from the game thread, so the
    edit ends a frame later than before. If the text field is cleaned up before then, the edit
    is dropped. Before, it left a paused timer that never ran and kept the text field in memory.
- Adding the same file to `CCTextureCache` from two threads at once, as when a game adds a file
  that `AddImageAsync` is loading, gives both threads the same texture.
  - Both loaded the file, and the second texture replaced the first in the cache. So the first
    caller's texture, often a sprite's, wasn't in the cache: `RemoveTexture` and
    `RemoveUnusedTextures` didn't see it, and the image was in memory twice. Now the texture
    stored first is kept, and the other is disposed.
  - `AddImage` reloads a cached texture that has lost its image, so both threads could reload
    it at once. `CCTexture2D.Reinit` now reloads a texture once at a time: a call made while
    another thread is reloading the texture returns at once. It can't wait for that reload,
    because on OpenGL that could deadlock the game thread.
  - So until the other thread's reload finishes, about a frame later, the texture has no
    image. `AddImage` can return it without one, and a sprite drawn with it in that time is
    drawn without its image. This only happens to a texture that has lost its image: after
    `CCGraphicsResource.DisposeAllResources`, a device reset, or unloading the content
    manager.
- Loading content on two threads at once no longer corrupts `CCContentManager`, as when the
  game thread loads while `CCTextureCache.AddImageAsync` is loading.
  - Its dictionaries of loaded and failed assets had no lock, so two loads at once could corrupt
    one for good, and every load after that threw `InvalidOperationException`. They now take a
    lock. Change `SearchPaths` and `SearchResolutionsOrder` before loading on another thread,
    because code that changes those lists can't take it. `CCParticleSystem`, which adds its
    plist's folder to `SearchPaths` while it loads, now goes through the lock.
  - An asset loaded while `Unload` ran is no longer kept. `Unload` disposed what the load had
    created, and the load then kept it, so every later load of it returned the disposed asset: a
    texture never drew again. Such a load now leaves the asset uncached, and the next load
    of it loads it again.
  - Two threads that load the same asset at once get the same one. Before, each got its own,
    the second replaced the first in the content manager, and the first stayed in memory until
    `Unload`. Now the one stored first is kept, and everything the other load created is
    disposed, such as a `SpriteFont`'s texture.
- Box2D's `b2World.Step` no longer throws `InvalidCastException` when an edge or chain shape on a
  dynamic body meets another edge or chain. Box2D doesn't collide edges and chains with each
  other, so they pass through each other. But `b2Contact.Create` made a circle contact for such a
  pair, and its first update cast the edge to a circle. Now `b2Contact.Create` returns null for
  them, as Box2D's own factory does, and the world makes no contact.
  - `b2Contact.Create` is now annotated as returning `b2Contact?`.
  - A contact made with `b2Contact`'s public constructor was always a circle contact, so one made
    for any other shapes threw `InvalidCastException` when it updated. The constructor now makes
    the contact that `b2Contact.Create` would, with its fixtures in the same order, and throws
    `ArgumentException` for two edges or chains.
- `CCAnimationCache.AddAnimationsWithFile` and `AddAnimationsWithDictionary` load animation
  plists in the original format, version 1. Those have no `properties` dictionary, and the cache
  read animations only from a plist that had one, so it added none of theirs and logged nothing.
  Now a plist without properties is read as version 1, as in cocos2d-x.
- `CCFocusManager.FocusNextItem` and `FocusPreviousItem` move the focus to the nearest item
  that can receive focus. `FocusNextItem` went to the last such item in the list instead of the
  next one. `FocusPreviousItem` went to the previous item even when it couldn't receive focus,
  as a hidden menu item can't. Going round from one end of the list to the other, or starting
  with no item focused, also took the first or last item whether it could receive focus or not.
  Now neither method moves the focus to an item that can't receive it. When no other item can
  receive focus, the focus stays where it is.
- With `CCFocusManager.Instance.Enabled` set, a game pad's d-pad moves the focus. On a standard
  game pad it never did: the manager took any released d-pad button for the end of a press, and
  some are always released. On a pad that reports fewer d-pad buttons, the focus moved only
  after a button had been held for `MenuScrollDelay`, and then on every frame. Now a press moves
  the focus at once, left or up to the previous item and right or down to the next. Holding the
  button moves it again every `MenuScrollDelay` milliseconds, by the game's time rather than the
  wall clock. `MenuScrollDelay` is now 250 by default instead of 50, so that a tap moves the
  focus only once. Each game pad has a hold of its own, and buttons for both directions at
  once, such as up and right, don't move the focus.
- On DesktopGL, Backspace or Delete in an empty `CCTextFieldTTF` no longer throws
  `ArgumentOutOfRangeException`. The field reads the keyboard itself there, and it threw on
  every frame the key was held. The scheduler caught each exception, so only a game that handles
  `CCScheduler.OnUnhandledException` saw them. Now the key deletes nothing, and holding it does
  nothing more, as with any key.
- A node's `Cleanup` no longer runs on the finalizer thread. `CCNode` had a finalizer that
  called `Cleanup` once the garbage collector collected a node, so it ran there, alongside the
  game thread. A subclass's override ran in full each time, even on a node already cleaned up,
  such as a child removed from its parent. For a node never cleaned up, the base `Cleanup` also
  read the scheduler's and the action manager's dictionaries there, which isn't safe while the
  game thread changes them. Collecting a node is cheaper too: waiting for the finalizer thread
  kept the node, and everything it referenced, alive for at least one more collection.
- A `CCTileMapAtlas` no longer throws `ArgumentException` when its `Color` or `Opacity` changes,
  directly or through an action such as `CCFadeTo` or `CCTintTo`. Both setters rebuild the map's
  quads, and the rebuild added each tile to an index that already had it.
- `CCControlButton.SetBackgroundSpriteForState` no longer throws `InvalidCastException` when the
  button has a preferred width and the new background isn't a `CCScale9Sprite`. It gives a
  nine-slice background the button's preferred size, but when the preferred width wasn't 0, it
  cast every background to `CCScale9Sprite` first.
- Removing a `CCControl`'s handlers with `RemoveTargetWithActionForControlEvent` or
  `RemoveTargetWithActionForControlEvents` now removes every match. Of two matching handlers
  next to each other in an event's list, the second stayed and still ran: a handler added
  twice, for example, or two actions of one target removed with a null action.

### Documentation

- `CONTRIBUTING.md` says that CI treats every warning as an error, including NuGet's
  vulnerability warnings and the warnings that MSBuild tasks log. Only the trim analysis
  warnings are exempt, until 3.0. Building with `-p:CI=true` applies the same rules locally.
- The README says how a Mac Catalyst or tvOS game that builds its content with
  `MonoGame.Content.Builder.Task` sets `MonoGamePlatform`: to `iOS`, for those two targets
  only.
- The roadmap says how often releases ship: once a month, early in the month, with urgent
  fixes in between.
- `CCLabel.SetTTFAtlasTextureSize` and `InitializeTTFAtlas` are documented. On iOS, Mac
  Catalyst and tvOS, an atlas's sizes should be powers of two up to 2048. Those platforms' GPUs
  draw some glyphs a pixel off in a bigger atlas, and can blur them at a size that isn't a power
  of two.

### Changed (internal)

- The package check that `pack.yml` runs on Linux, macOS and Windows also checks the size
  `CCLabel` draws text at, and that it draws all of each glyph.
- The test app builds its content with MGCB 3.8.6.1, the MonoGame it runs on. It was still on
  3.8.4.1. It no longer builds `Images/test_image.tiff`, which MGCB 3.8.6.1 can't import: the
  PNG and JPEG copies build the same asset.
- WindowsDX labels pass Direct2D the colour and rectangle types from SharpDX itself, so the
  engine no longer needs `SharpDX.Mathematics`, which MonoGame 3.8.6.1 doesn't bring in.
- CI uses releases of its GitHub Actions that run on Node.js 24, because GitHub has deprecated
  Node.js 20. CI still builds with the runner image's .NET SDK.

## 2.9.1 - 2026-11-04

A patch release with one fix: `CCLabel` works on Linux and macOS desktop again. From 2.6.0 to
2.9.0, the package's first `CCLabel` threw on both. No API changes and nothing to migrate: bump
the package reference to 2.9.1.

### Fixed

- **`CCLabel` on Linux and macOS no longer throws `TypeInitializationException`.** The package's
  desktop assembly is built on Windows, so it carries the Windows label backend to every desktop
  OS. That backend's code already hands Linux and macOS to the Skia backend, but it also made a
  `System.Drawing` font collection in `CCLabel`'s type initializer, which throws on Linux and
  macOS before that code can run. It now makes the collection the first time it loads a `.ttf`
  font, which only happens on Windows. On Windows, the only change is when the collection is
  made.

  So 2.6.1's changes to the Linux and macOS label backend only reach the package's users now.
  Labels there draw as they did in the 2.5.10 Linux and macOS packages: at about two-thirds of
  the font size, with wide gaps between the letters, and with accents above capital letters cut
  off. This release doesn't change that.

### Changed (internal)

- Before it publishes, `pack.yml` installs the packed packages on Linux, macOS and Windows and
  checks `CCLabel` on each, with the new `Tests/Cocos2DMono.PackageCheck`. A build on Linux or
  macOS compiles that OS's own label backend, so only the packed assembly shows what a game
  gets there.

## 2.9.0 - 2026-10-30

The last of the nullable reference type annotations that started in 2.7.0. The director and
scheduler, the platform code (plists, content loading and the runtime classes), the embeddable
view, the controls, the scroll views, the CCB reader and all of Box2D now say which of their
members can be null. So every part of the engine and Box2D is annotated, except the deprecated
zlib port. Converting them turned up the bugs fixed below, among them a
`b2Body.DestroyFixture` that could hang and a Box2D world that stayed locked after a callback
threw. Zlib-compressed TMX layers now decompress with .NET's `System.IO.Compression`, so the
bundled zlib port is deprecated, and 3.0 removes it. The packages are also built with the .NET
SDK's own Source Link, so the build no longer uses a package with a known vulnerability.

### ⚠️ Upgrading

Bump the package reference to 2.9.0. Apart from nullability and the zlib port's deprecation, no
public API changed or went away since 2.8.0, so nothing stops compiling unless the build treats
the new nullable or obsolete warnings as errors. Four things can still affect a game:

- **New warnings in projects that enable nullable.** Using one of the newly annotated members
  without a check, such as `CCDirector.RunningScene`, `CCTableView.CellAtIndex` or
  `b2Body.Next`, now raises a nullable warning (CS86xx). As with 2.7.0 and 2.8.0,
  `<WarningsNotAsErrors>nullable</WarningsNotAsErrors>` keeps them as warnings in a build with
  `TreatWarningsAsErrors`. Code that implements or overrides a member whose parameters became
  nullable is warned too, until its signature matches: an `ICCSAXDelegator.StartElement`
  implementation should declare `string[]? atts`, and a custom CCB node loader's overrides
  should declare `CCNode? parent`, as Changed describes.
- **The bundled zlib port is obsolete.** Code that uses `Cocos2D.Compression.Zlib` gets an
  obsolete warning (CS0618). Switch to `System.IO.Compression.ZLibStream` before 3.0 removes
  the port.
- **Some failures throw a more specific exception.** For example, a sprite frame, animation or
  particle plist that lacks a value it needs throws `InvalidDataException`, and so does
  `CCBReader.CreateSceneWithNodeGraphFromFile` for a file it can't read. `b2World.CreateJoint`
  throws `ArgumentException` for a definition without both bodies. Before, most of these threw
  `NullReferenceException`. Code that catches `NullReferenceException` from the engine should
  handle the new exceptions; Changed and Fixed list each one.
- **Some fixes change what existing code does.** Check code that worked around the old
  behavior:
  - `b2World.CreateBody`, `b2World.CreateJoint` and `b2Body.CreateFixture` throw
    `InvalidOperationException` while the world is stepping, such as in a contact callback,
    instead of returning null. So does `b2World.Step`, which used to run a whole step inside
    the current one. Make these calls after `Step` returns.
  - A particle plist without a `textureFileName` gets its embedded texture instead of the
    default texture.
  - `CCContentManager.Load<string>` no longer returns null for a content file without any
    text. It tries the raw file, and throws `ContentLoadException` if that fails too.
  - A corrupt zlib-compressed TMX layer throws `InvalidDataException` instead of the port's
    `ZStreamException`.

Building the engine from source needs .NET SDK 10.0.303 or later, as Security explains. Games
that use the packages aren't affected.

### Changed

- **Nullable annotations for the director, the scheduler and the other root files**
  (`CCDirector`, `CCScheduler`, `CCTimer`, `CCCamera2D`, `CCConfiguration`, `CCContent` and
  `CCDrawingPrimitives`). The visible changes:
  - `CCDirector.RunningScene`, `NotificationNode` and `Delegate` are nullable: there's no
    running scene until the first one starts, and no notification node or projection delegate
    until one is set.
  - `CCScheduler.UnscheduleSelector`, `UnscheduleAllForTarget` and `UnscheduleUpdateForTarget`
    accept null, which does nothing, as before. `CCScheduler.OnUnhandledException` is a nullable
    event.
  - `CCTimer.Selector` is nullable: a timer made with the parameterless constructor has none.
  - `CCCamera2D.FollowTarget` is nullable: the camera follows nothing until `Follow` is called,
    and again after `Unfollow`.
  - `CCContent.Content` is nullable until the content reader sets it.
  - `CCDirector.PopScene(t, transition)` accepts a null transition.

  Overrides of `CCDirector.Init` must call the base method, which creates the scheduler, the
  action manager and the dispatchers. The compiler can't check this, because those fields are
  private.
- **Zlib-compressed TMX layers** (`compression="zlib"`) decompress with .NET's
  `System.IO.Compression.ZLibStream` instead of the bundled zlib port. A corrupt one throws
  `InvalidDataException` instead of the port's `ZStreamException`.
- **Nullable annotations for the plist classes** (`PlistDocument`, `PlistDictionary`,
  `PlistArray`, `PlistObjectBase` and the classes for each type of value). The visible changes:
  - `PlistObjectBase.AsString`, `AsBinary`, `AsArray` and `AsDictionary` are nullable. They
    return null for a key that a dictionary doesn't have, and `AsArray` and `AsDictionary` also
    return null for some values of other types, such as a boolean. The overrides that always
    return a value aren't nullable: `PlistString.AsString`, `PlistString.AsBinary`,
    `PlistData.AsBinary`, `PlistArray.AsArray` and `PlistDictionary.AsDictionary`.
  - `PlistDocument.Root` is nullable: a document made with the parameterless constructor has no
    root, and neither does one read from a plist without a root object.
  - `PlistDictionary.TryGetValue` returns null for a missing key, and `PlistDictionary.Keys` is
    null for a dictionary that doesn't keep its keys in order.
- **Nullable annotations for content loading** (`CCContentManager`, `CCFileUtils`,
  `CCSAXParser`, `ICCSAXDelegator`, `CCDictMaker`, `CCSpriteFontCache`, `CCFontManager` and the
  content readers). The visible changes:
  - `CCContentManager.TryLoad` returns a nullable value: the type's default, such as null, when
    the asset can't be loaded.
  - `CCContentManager.SharedContentManager` isn't nullable, though it's null until
    `CCApplication` loads its content or a `CCGameView` starts.
  - `CCSpriteFontCache.GetFont` and `TryLoadFont` return a nullable `SpriteFont`, and
    `CCFontManager.ResolveFontPath` a nullable path. `CCFontManager.RegisterTTF`, `IsTTFFont`
    and `ResolveFontPath` accept null, which they already handled.
  - `ICCSAXDelegator.StartElement`'s attributes are nullable, because the parser passes null
    for an element without any. Implementations should declare `string[]? atts`.
  - `CCDictMaker`'s public fields are nullable, and so are the dictionaries and arrays it
    returns, including `CCFileUtils.DictionaryWithContentsOfFile`'s.
- **Nullable annotations for the runtime classes** (`CCDrawManager`, `CCApplication`,
  `CCFocusManager`, `CCAccelerometer`, `CCRawList`, `CCTask`, `CCLog` and the rest of
  `cocos2d/platform`). The visible changes:
  - `CCApplication.SharedApplication` is nullable, because a `CCGameView` has no application.
    So are `CCApplication.GameTime` until the first update, `TouchDelegate`, and the game pad
    and gesture events.
  - `CCDrawManager.BindTexture` and both `SetRenderTarget` overloads accept null, which they
    already handled, and `GetRenderTarget` returns null while drawing goes to the screen.
  - `CCDrawManager.GraphicsDevice`, `spriteBatch`, `PrimitiveEffect` and `AlphaTestEffect`
    aren't nullable, though they're null before `CCDrawManager.Init` and after
    `PurgeDrawManager`.
  - `CCAccelerometer.SetDelegate` accepts null, which removes the delegate.
  - `CCFocusManager.ItemWithFocus` is nullable, and so is the previous item that
    `OnFocusChanged` passes when nothing had focus.
  - `CCLog.Log`'s format arguments can be null. `CCTask.RunAsync`'s completion callback is
    nullable, and it receives null.
- **Nullable annotations for the embeddable view** (`CCGameView` and its Android, iOS and
  desktop hosts). The visible changes:
  - `CCGameView.RunningScene` and `SplitScreenScene` are nullable, because a view has no scene
    until one runs.
  - `CCGameView.GraphicsDevice` is nullable. It's null until the view initialises, unless a
    constructor took an existing device.
  - On Android, `CCGameView.Game` and `AndroidView` are nullable. They're null until
    `StartGame` makes the view's own game, and stay null for a view made from an existing
    `Game`.
- **Nullable annotations for the controls** (`CCControl`, `CCControlButton`, `CCControlSlider`,
  `CCControlSwitch`, `CCControlStepper`, `CCControlPotentiometer`, the colour pickers and
  `CCScale9Sprite`). The visible changes:
  - `CCControlButton.GetTitleLabelForState` and `GetBackgroundSpriteForState` are nullable,
    because they return null when neither the state nor `Normal` has one. So are `TitleLabel`
    and `BackgroundSprite`, which the button sets from them when it lays itself out.
  - `CCControl.RemoveTargetWithActionForControlEvent` and `RemoveTargetWithActionForControlEvents`
    accept a null target or action, which matches any, as their documentation says.
  - `CCControlSwitch`'s constructor with labels and `CCControlSwitchSprite.InitWithMaskSprite`
    accept null labels, and `CCControlSwitchSprite.OnLabel` and `OffLabel` are nullable.
  - `CCScale9Sprite.InitWithBatchNode` accepts a null batch node, which makes an empty sprite.
    The protected fields for its batch node and its nine sprites are nullable, because an empty
    sprite has none.
  - The events of `CCControlButton`, `CCControlSwitch` and `CCControlStepper` are nullable.
  - A `CCControlStepper`, `CCControlPotentiometer`, `CCControlHuePicker` or
    `CCControlSaturationBrightnessPicker` made with the parameterless constructor needs its init
    method to run before it's used. Its sprites and labels aren't nullable, though they're null
    until then.
- **Nullable annotations for the scroll views** (`CCScrollView`, `CCTableView`,
  `CCTableViewCell` and `CCArrayForObjectSorting`). The visible changes:
  - `CCScrollView.Delegate` and `CCTableView.Delegate` are nullable: a view has no delegate
    until one is set.
  - `CCTableView.CellAtIndex` and `DequeueCell` are nullable, because they return null when
    there's no such cell. So is `CCArrayForObjectSorting.ObjectWithObjectID`.
  - The `CCScrollView` and `CCTableView` constructors that take a container accept null, which
    makes a default one, as the constructors without a container do.
  - A `CCTableView` made with the parameterless constructor needs `InitWithViewSize` to run and
    `DataSource` to be set before it's used. `DataSource` isn't nullable, though it's null until
    then.
- **Nullable annotations for the CCB reader** (`CCBReader`, `CCBAnimationManager`, `CCNodeLoader`,
  `CCNodeLoaderLibrary` and the CCB value, keyframe and sequence classes) **and Box2D's
  `CCBox2dDraw`**. The visible changes:
  - The `parent` parameter of `CCNodeLoader.LoadCCNode`, `ParseProperties` and every
    `ParsePropType…` and `OnHandlePropType…` method is nullable, because a file's root node has
    no parent. Overrides in custom loaders should declare `CCNode? parent`.
  - `CCNodeLoader.ParsePropTypeSpriteFrame`, `ParsePropTypeAnimation`, `ParsePropTypeTexture`,
    `ParsePropTypeBlock`, `ParsePropTypeBlockCcControl` and `ParsePropTypeCcbFile` are nullable.
    So are the values that `OnHandlePropTypeSpriteFrame`, `OnHandlePropTypeAnimation`,
    `OnHandlePropTypeTexture`, `OnHandlePropTypeBlock` and `OnHandlePropTypeCCBFile` receive,
    because a property can be empty and a sprite frame or texture can be missing.
  - `ICCBSelectorResolver`'s methods return nullable delegates, because the reader skips a
    selector that no resolver handles.
  - `CCBReader.ReadNodeGraphFromFile`, `ReadNodeGraphFromData` and `ReadFileWithCleanUp` are
    nullable, because they return null for a file they can't read. They accept a null owner, and
    the constructors accept a null assigner, resolver and listener.
  - Also nullable: `CCBReader.MemberVariableAssigner`, `SelectorResolver` and `Owner`;
    `CCBAnimationManager.RootNode`, `Delegate`, `DocumentControllerName`, `RunningSequenceName`
    and `GetLastCompletedSequenceName`; `CCBSequence.CallBackChannel` and `SoundChannel`;
    `CCBFile.FileNode`; and `CCBKeyframe.Value`.
  - `CCBReader.CCBRootPath` is empty instead of null until it's set, as in cocos2d-x. The
    reader's lists of owner outlets, owner callbacks and animation managers are empty instead of
    null until a file fills them.
- **Nullable annotations for Box2D's collision, math and rope code** (`box2d/Collision`,
  `box2d/Common` and `box2d/Rope`). The visible changes:
  - `b2DynamicTree<T>.b2TreeNode.userData` and `b2DynamicTree<T>.GetUserData` are nullable,
    because only a leaf has user data. `GetUserData` returns the default for an ID that isn't a
    proxy, as in Box2D. `b2BroadPhase.GetUserData` isn't nullable, because its tree's user data
    is a struct.
  - `b2ChainShape.Vertices` isn't nullable, though it's null until `CreateLoop` or `CreateChain`
    runs.
- **Nullable annotations for Box2D's world, bodies and fixtures** (`b2World`, `b2Body`,
  `b2Fixture`, `b2ContactManager`, `b2Island` and the definitions, listeners and callbacks in
  `box2d/Dynamics`). The visible changes:
  - The lists of bodies, joints, fixtures and contacts end with null, so these are nullable:
    `b2World.BodyList` and `JointList`; `b2Body.Next`, `Prev`, `FixtureList`, `JointList` and
    `ContactList`; `b2Fixture.Next`; and `b2ContactManager.ContactList`.
  - A world has no destruction listener, contact filter, contact listener or debug draw until
    one is set. `b2World.SetDestructionListener`, `SetContactFilter`, `SetContactListener` and
    `SetDebugDraw` accept null, and `b2ContactManager.ContactFilter` and `ContactListener` are
    nullable. So is `b2ContactListener.b2_defaultListener`, which nothing sets.
  - `b2BodyDef.userData`, `b2FixtureDef.userData`, `b2Body.UserData` and `b2Fixture.UserData`
    are nullable. So is `b2FixtureDef.shape`, though `b2Body.CreateFixture` needs one.
  - `b2Fixture.Body` and `Shape` aren't nullable, though they're null until `Create` runs and
    after the fixture is destroyed. `b2Body.CreateFixture` runs `Create`. The `BroadPhase` and
    `Callback` of `b2WorldQueryWrapper` and `b2WorldRayCastWrapper` aren't nullable either,
    though they're null until they're set.
  - `b2Island.m_bodies`, `m_contacts` and `m_joints` are empty instead of null when the island
    is made with a capacity of 0 for them.
- **`b2World.CreateBody`, `b2World.CreateJoint` and `b2Body.CreateFixture` throw
  `InvalidOperationException` while the world is stepping**, for example in a contact callback.
  Before, they returned null, which usually led to a `NullReferenceException` later. Create
  bodies, joints and fixtures after `Step` returns.
- **`b2World.Step` throws `InvalidOperationException` while the world is stepping**, for example
  in a contact callback. Before, it ran a whole step in the middle of the current one, and
  unlocked the world when it finished.
- **Nullable annotations for Box2D's contacts and joints** (`box2d/Dynamics/Contacts` and
  `box2d/Dynamics/Joints`). With these, all of Box2D is annotated. The visible changes:
  - The lists end with null, so these are nullable: `b2Contact.Next` and `Prev`,
    `b2ContactEdge.Next` and `Prev`, `b2Joint.Next` and `Prev`, `b2JointEdge.Next` and `Prev`,
    and what `b2Contact.GetNext` and `GetPrev` and `b2Joint.GetNext` return.
  - `b2JointDef.BodyA`, `BodyB` and `UserData`, `b2GearJointDef.joint1` and `joint2`, and a
    joint's user data (`GetUserData` and `SetUserData`) are nullable. A new definition has no
    bodies or joints until they're set.
  - `b2ContactEdge.Contact` and `Other` and `b2JointEdge.Joint` and `Other` aren't nullable. A
    joint edge's are null until `b2World.CreateJoint` adds the joint to its bodies' lists.
  - `b2ContactConstraint.BodyA`, `BodyB` and `contact` aren't nullable, though they're null in a
    constraint that no step has used yet.
  - `b2Contact.Update` accepts a null listener.
- **Sprite frame, sprite sheet, animation and particle plists that lack a value they need**
  throw an `InvalidDataException` that says what's missing. So does one whose root isn't a
  dictionary. Before, most of these threw `NullReferenceException`, `NotSupportedException` or
  `ArgumentNullException`. Code that catches those exceptions should handle the new one; Fixed
  lists each case.

### Deprecated

- **The bundled zlib port, `Cocos2D.Compression.Zlib`** (`ZInputStream`, `ZOutputStream`,
  `ZStream`, `ZStreamException`, `Deflate`, `SupportClass` and `zlibConst`), is obsolete and will
  be removed in 3.0. The engine no longer uses it. Use `System.IO.Compression.ZLibStream`
  instead.

### Fixed

- A `CCTimer` made with the parameterless constructor no longer throws `NullReferenceException`
  on its second update. It has no scheduler or selector, so updating it does nothing.
- `CCDirector.DeserializeState` no longer puts a null in the scene stack for a saved type that
  isn't a scene. The saved scene list ends there instead, as it already did at a type the game
  no longer has.
- A format-3 sprite frame without an `aliases` array no longer throws `NullReferenceException`
  in `CCSpriteFrameCache` or `CCSpriteSheet`. It has no aliases, as in cocos2d-x.
- `CCSpriteFrameCache.RemoveSpriteFramesFromDictionary` does nothing for a dictionary without
  frames, instead of throwing `NullReferenceException`.
- `CCAnimationCache` no longer throws `NullReferenceException` for animation properties without
  a `spritesheets` array. It loads no sprite sheets for them.
- A particle plist without a `textureFileName` gets its embedded texture. The missing name was
  read as null, which made the texture cache throw, so the system got the default texture.
- A particle plist whose texture file can't be loaded and that has no `textureImageData` no
  longer throws `NullReferenceException` in release builds. The system gets no texture, as it
  already did for empty `textureImageData`.
- A sprite frame, animation, animation frame, SpriteKit image or SpriteKit subimage that isn't a
  dictionary throws `InvalidDataException` instead of `NullReferenceException` or
  `NotImplementedException`. So do a SpriteKit image without a `subimages` array and a plist
  whose root isn't a dictionary, though a sprite sheet read from a stream still throws
  `ContentLoadException` for its root.
- A sprite frame without one of the rectangles, points or sizes its format needs throws an
  `InvalidDataException` that names the key, instead of `NotSupportedException`. So does an
  animation frame without a `spriteframe`, which threw `ArgumentNullException`, and a SpriteKit
  image without a `path` or a subimage without a `name`.
- `CCLabelAtlas` throws `ArgumentException` for a character map without a `textureFilename`, as
  it does for one whose root isn't a dictionary. It used to pass a null file name to the texture
  cache.
- `PlistDocument.Write` writes a plist without a root object for a document that has no root,
  instead of throwing `NullReferenceException`. Loading a plist without a root object into a
  document also clears the root it had, which it used to keep.
- A `PlistArray` or `PlistDictionary` made from a collection that holds null throws
  `InvalidCastException`, as for other values it can't convert, instead of
  `NullReferenceException`.
- A plist with a `<data>` value no longer makes `CCSAXParser` throw `NullReferenceException`.
  `CCDictMaker`, and so `CCFileUtils.DictionaryWithContentsOfFile`, skips the value and reads
  the rest.
- A TMX map without a `width` or `height` throws an `InvalidDataException` that names it,
  instead of `ArgumentNullException`.
- `CCFileUtils.FullPathFromRelativeFile` resolves a file relative to an empty path instead of
  throwing `ArgumentNullException`.
- `CCContentManager.LoadFilenameLookupDictionaryFromFile` throws `InvalidDataException` for a
  file whose root isn't a dictionary, instead of passing null to
  `SetFilenameLookupDictionary`.
- `CCContentManager.Load<string>` no longer returns null for a content file without any text.
  It tries the raw file instead, as it does when the content file can't be read, and throws
  `ContentLoadException` if that fails too.
- A node with the game pad enabled no longer throws `NullReferenceException` when it enters or
  exits a scene in a `CCGameView`, which has no `CCApplication` to raise game pad events.
- `CCFocusManager.FocusNextItem` and `FocusPreviousItem` no longer throw
  `NullReferenceException` after the focused item is removed when it was the only one. No item
  gets focus.
- A pooled `CCRawList` can be added to after `Clear(true)`. Returning its buffer to the pool
  left the list without one, so the next `Add` threw `NullReferenceException`.
- `CCDrawManager.SetOrientation` throws `InvalidOperationException` when `InitializeDisplay`
  hasn't run, as in a `CCGameView`, instead of `NullReferenceException`.
- Reinitializing or disposing the graphics resources, as a device reset does, no longer throws
  `NullReferenceException` when the garbage collector frees a resource partway through.
- On iOS, a `CCLabel` with a `.ttf` font finds the content directory in a `CCGameView` instead
  of throwing `NullReferenceException`.
- On Android, setting `CCGameView.Paused` after `StartGame`, but before the view's own game
  has initialised, no longer throws `NullReferenceException`.
- On iOS, a touch that reaches a `CCGameView` before its game starts is ignored instead of
  throwing `NullReferenceException`.
- `CCGameView.ViewCreated` handlers get `EventArgs.Empty` instead of null.
- `CCControl.IsTouchInside` and `CCControlSlider.IsTouchInside` test the touch in world space
  for a control without a parent, instead of throwing `NullReferenceException`.
- A `CCControlButton` can have a title node that isn't a label. Before, making one threw
  `NullReferenceException`, and laying it out threw `InvalidCastException`.
- `CCControlButton.GetTitleTtfForState`, `SetTitleTtfSizeForState` and `GetTitleBmFontForState`
  treat a title node that isn't a label as having no font, instead of throwing
  `InvalidCastException`.
- Setting `CapInsets` on a `CCScale9Sprite` that has no image yet does nothing, instead of
  throwing `NullReferenceException`.
- `CCScale9Sprite` throws `ArgumentException` for a sprite frame name that isn't in the sprite
  frame cache, and for a sprite frame or sprite without a texture. Before, these threw
  `NullReferenceException`.
- `CCTableView.TouchEnded` reports the touched cell for a table view without a parent, instead
  of throwing `NullReferenceException`.
- `CCNodeLoaderLibrary.SharedInstance` no longer throws `ArgumentException` the first time it's
  used. It registered the default loaders a second time.
- A `CCBReader` made with the parameterless constructor reads files with the shared node loader
  library, instead of throwing `NullReferenceException`.
- Reading a JavaScript-controlled CCB file with owner outlets or callbacks no longer throws
  `NullReferenceException`.
- When a sequence finishes, `CCBAnimationManager` tells its delegate the sequence's name, instead
  of throwing `NullReferenceException`.
- `CCBAnimationManager.RunAnimationsForSequenceIdTweenDuration`, and the methods that run a
  sequence by name, throw `ArgumentException` for a sequence that doesn't exist and leave the
  running sequence alone. Before, they threw `NullReferenceException` after stopping it.
- A sprite frame or texture that a CCB file uses but that can't be found is skipped. Before, a
  missing texture threw `NullReferenceException` while the file loaded, and so did a missing
  frame for a `CCScale9Sprite`. A missing frame in an animation threw when its keyframe played.
- `CCBReader.CreateSceneWithNodeGraphFromFile` throws `InvalidDataException` for a file it can't
  read: no file name, a file without the CCB header, or one of another version. So does reading a
  CCB file node whose own file can't be read. Before, these threw `NullReferenceException`, and a
  file shorter than the header threw `IndexOutOfRangeException`.
- Setting an extra property on an embedded CCB file that declares none no longer throws
  `NullReferenceException`. The property is skipped, as in cocos2d-x.
- `CCBox2dDraw` loads its font in a `CCGameView`, which has no `CCApplication`, instead of
  throwing `NullReferenceException`.
- `b2Vec2`, `b2AABB` and `b2ContactFeature` `Equals(object)` return false for null or a value of
  another type, instead of throwing.
- `b2Body.DestroyFixture` no longer hangs. It looped forever for any fixture but the body's two
  newest.
- `b2World.DrawShape` and `DrawJoint` do nothing for a world without a debug draw, instead of
  throwing `NullReferenceException`.
- `b2Body.CompareTo(null)` returns a positive number, as `IComparable<T>` requires, instead of
  throwing `NullReferenceException`.
- `b2World.Step` unlocks the world when a callback throws, such as a contact listener that
  creates a body. Before, the world stayed locked until a later `Step` finished, so changes such
  as creating or destroying a body failed or did nothing.
- `b2World.Step` locks the world while it looks for new contacts, as it does for the rest of the
  step. Before, a contact filter called then could change the world or step it again, and a
  nested step could add the same contact twice.
- `b2Body.CreateFixture` throws `ArgumentException` for a fixture definition without a shape,
  instead of `NullReferenceException`.
- `b2World.CreateJoint` throws `ArgumentException` for a definition without both bodies, a gear
  joint definition without both joints, and a definition whose type it can't create, such as a
  plain `b2JointDef`. Before, these threw `NullReferenceException` or failed an assert, and a
  definition without `BodyB` left the joint half-added to the world.
- `b2Contact`'s public four-argument constructor no longer throws `NullReferenceException`. It
  still makes a circle contact whatever the shapes are, so use `b2Contact.Create` for other
  shapes.

### Security

- The packages are built with the .NET SDK's own Source Link instead of the
  `Microsoft.SourceLink.GitHub` 8.0.0 package, whose `Microsoft.Build.Tasks.Git` dependency has
  an information disclosure vulnerability (CVE-2026-62900). The Source Link information in the
  packages is unchanged. Building the engine from source needs .NET SDK 10.0.303 or later.

### Documentation

- `CONTRIBUTING.md` and the roadmap say that nullable annotations cover the engine and Box2D.
  Every file is converted except the deprecated zlib port, which keeps `#nullable disable`
  until 3.0 removes it.
- 2.8.0's notes no longer say that the compiler warns about an override of `CCDrawNode.Init`
  that doesn't call the base method. It can't, because the field that method sets is private.
  Overrides of the other init methods those notes list are still warned.

## 2.8.0 - 2026-10-23

More nullable reference type annotations, continuing 2.7.0. The menus, the misc nodes
(clipping, draw, lightning, motion streak, parallax scroll, progress timer and render texture),
the tile maps and the support helpers now say which of their members can be null. Converting
them turned up the bugs fixed below. The engine also stops bundling its own gzip code: TMX
layers, particle textures and `ZipUtils` now decompress with .NET's `System.IO.Compression`.
The director and scheduler, the platform code, the extensions and Box2D follow in later 2.x
releases.

### ⚠️ Upgrading

Bump the package reference to 2.8.0. Apart from nullability, no public API changed or went away
since 2.7.0, so nothing stops compiling unless the build treats the new nullable warnings as
errors. Three things can still affect a game:

- **New warnings in projects that enable nullable.** Using one of the newly annotated members
  without a check, such as `CCMenu.SelectedItem`, `CCTMXTiledMap.LayerNamed` or the result of
  `CCUserDefault.GetStringForKey` with a null default, now raises a nullable warning (CS86xx).
  As with 2.7.0, `<WarningsNotAsErrors>nullable</WarningsNotAsErrors>` keeps them as warnings
  in a build with `TreatWarningsAsErrors`. A subclass that overrides one of the init methods
  listed under Changed is also warned until it calls the base method, except for
  `CCDrawNode.Init`.
- **Some failures throw a more specific exception.** For example, `CCMenu.AddChild` throws
  `ArgumentException` for a child that isn't a menu item, in release builds too;
  `CCProgressTimer` throws `ArgumentNullException` for a null sprite; and a malformed TMX file
  throws `InvalidDataException`. Before, they threw `NullReferenceException`, sometimes much
  later, or quietly made a node that didn't work. Code that catches `NullReferenceException`
  from the engine should handle the new exceptions; Fixed lists each one.
- **Some fixes change what existing code does.** Check code that worked around the old
  behavior:
  - Gzip data with a bad checksum is rejected, where it used to decompress into wrong tiles or
    pixels.
  - A particle system whose embedded texture can't be loaded gets the default texture instead
    of none.
  - `CCImageTGA.imageData` and `CCTMXLayerInfo.Tiles` are empty arrays, not null, on objects
    made with the parameterless constructor.

### Changed

- **Nullable annotations for the menus** (`CCMenu` and the menu items). The visible changes:
  - `CCMenu.SelectedItem` and `FocusedItem` are nullable: no item is selected or has the focus
    until one is touched or focused.
  - `CCMenuItem`'s `OnActivated`, `OnSelected` and `OnUnselected` events are nullable, and so
    is the selector its constructor, `InitWithTarget` and `SetTarget` take.
  - `CCMenuItemLabel.Label` and `CCMenuItemSprite`'s `NormalImage`, `SelectedImage` and
    `DisabledImage` are nullable. Each can be set to null, and an item made with the
    parameterless constructor has none.
  - `CCMenuItemImage`'s constructors, and `CCMenuItemSprite`'s constructors that take image
    nodes, accept null for the selected and disabled images. The four-argument ones accept it
    for the normal image too.

  Overrides of `CCMenuItemFont.InitWithString` must set the font name, for example by calling
  the base method; the compiler now checks.
- **Nullable annotations for the misc nodes** (the clipping, draw, lightning, motion streak,
  parallax scroll, progress timer and render texture nodes). The visible changes:
  - `CCClippingNode.Stencil` is nullable, and so is the stencil `Init` takes: a clipping node
    made with the parameterless constructor has none.
  - `CCMotionStreak.Texture` is nullable: a streak made with the parameterless constructor has
    none, and neither has one whose texture file couldn't be loaded.
  - `CCParallaxScrollNode.BatchNode` is nullable: a node made with the parameterless
    constructor doesn't batch its sprites.

  Overrides of `CCDrawNode.Init` and `CCRenderTexture.InitWithWidthAndHeight` must call the
  base method, and overrides of `CCProgressTimer.InitWithSprite` must set the sprite, for
  example by calling the base method. The compiler checks the last two, but not
  `CCDrawNode.Init`, whose field is private. Overrides of `CCMotionStreak.InitWithFade` that
  take a texture should declare it nullable.
- **Nullable annotations for the tile maps** (TMX maps with their layers, object groups and
  tilesets, tile map atlases and parallax nodes). The visible changes:
  - `CCTMXTiledMap.LayerNamed` and `ObjectGroupNamed`, `CCTMXObjectGroup.ObjectNamed` and
    `CCTMXLayer.TileAt` return null for a name or position with nothing there, as they already
    did.
  - `CCTMXLayer.Tiles` and `CCTileMapAtlas.TGAInfo` are nullable: `ReleaseMap` drops them.
  - `CCTMXMapInfo.TMXFileName` is nullable: a map read from a stream has no file name.
  - `CCTMXTilesetInfo.m_sName` and `m_sSourceImage`, `CCTMXObjectGroup.GroupName` and
    `CCPointObject.Child` are nullable until they're set.
  - `CCTMXLayerInfo.Tiles` is an empty array, not null, for a layer info made with `new`.

  Overrides of `CCTMXLayer.InitWithTilesetInfo` and `CCTMXTiledMap.InitWithTmxFile` must call
  the base method; the compiler now checks.
- **Nullable annotations for the support helpers** (`CCUserDefault`, `CCObjectPool`, the
  `CCPoint`, `CCSize` and `CCRect` type converters, `CCUtils` and `CCImageTGA`). The visible
  changes:
  - `CCUserDefault.GetStringForKey` accepts a null default, which it returns for a missing key.
    With a non-null default, the result is non-null.
  - `CCObjectPool`'s optional `parent` is nullable.
  - `CCPointConverter.CCPointFromString`, `CCSizeConverter.CCSizeFromString`,
    `CCRectConverter.CCRectFromString` and `CCUtils.SplitWithForm` accept null, which gives
    zero (or false), as it already did.
  - `CCImageTGA.imageData` is an empty array, not null, for an image made with the
    parameterless constructor.

  Overrides of the converters' `ConvertFrom` and `ConvertTo` should declare `context`,
  `culture` and `ConvertTo`'s `value` nullable, as `TypeConverter` does.
- **Gzip data is decompressed with .NET's `System.IO.Compression`.** That covers TMX layers with
  `compression="gzip"`, gzip-compressed particle textures and `ZipUtils.InflateMemory`. The engine
  used to bundle an internal port of an old zlib library, from before Windows Phone had
  `System.IO.Compression`; it's removed. No public API changes.

### Fixed

- Giving the focus to a `CCMenu` with no items no longer throws `NullReferenceException`.
- Pressing a gamepad button while a `CCMenu` has the focus but none of its items does no
  longer throws `NullReferenceException`; nothing is selected.
- `CCMenu.AddChild` throws `ArgumentException` for a child that isn't a menu item, in release
  builds as well as debug ones. Release builds used to add it, leaving a null in the menu's
  item list that threw `NullReferenceException` when the menu entered a scene.
- A `CCMenuItemToggle` made with the parameterless constructor starts with an empty item list,
  so `AddSubItem` and `Enabled` no longer throw `NullReferenceException`.
- Enabling or disabling a `CCMenuItemLabel` that has no label no longer throws
  `NullReferenceException`.
- `CCMenuItemLabel.Text` and `SetString` throw `InvalidOperationException` for an item with no
  label, or whose label has no text, instead of `NullReferenceException`. So do
  `CCMenuItemFont`'s `ItemFontName`, `ItemFontSize` and `Color` setters, which rebuild the
  label from its text.
- A `CCLightningStreak` made with the parameterless constructor no longer throws
  `NullReferenceException` when it updates. It has no track to follow, so it stays where it is.
- `CCParallaxScrollNode`'s sprite sheet constructor throws `ArgumentException` for a sheet whose
  first frame has no texture, instead of `NullReferenceException`.
- `CCProgressTimer`'s constructor and `Sprite` setter throw `ArgumentNullException` for a null
  sprite. The constructor used to make a timer that drew nothing, and replacing a sprite with
  null threw `NullReferenceException` after clearing it.
- A TMX map with a layer whose tiles are all empty no longer throws `NullReferenceException`
  when it's built. Such a layer has no tileset to draw with, so it isn't created, as in
  cocos2d-x 3, and `LayerNamed` returns null for it.
- A TMX map read from a stream (`CCTMXMapInfo` and `CCTMXTiledMap` from a `StreamReader`) no
  longer throws `ArgumentNullException` at its first tileset image. With no map file for the
  image path to be relative to, the path is used as written, without its extension.
- `CCTMXTiledMap.LayerNamed` returns null on a map with no layers, instead of throwing
  `NullReferenceException`.
- `CCTMXObjectGroup.ObjectNamed` skips objects without a name. An unnamed object before the one
  asked for made it throw `KeyNotFoundException`.
- Gzip-compressed layer data that can't be decompressed leaves the layer empty, as the logged
  error intends, instead of throwing `NullReferenceException`.
- A malformed TMX file with a `<tile>`, `<image>`, `<data>`, `<object>`, `<property>` or
  `<polygon>` element outside the element it belongs to throws an `InvalidDataException` that
  names the element, instead of `NullReferenceException`.
- `CCTMXLayer` throws `ArgumentException` for a tileset with no image, or one whose image can't
  be loaded. It used to fail inside the texture cache or throw `NullReferenceException`.
- The `CCPoint`, `CCSize` and `CCRect` type converters convert a null value to an empty string,
  as `TypeConverter` does, instead of throwing `NullReferenceException`. For example,
  `TypeDescriptor.GetConverter(typeof(CCPoint)).ConvertToString(null)`.
- Gzip data whose checksum doesn't match is rejected, like other data that can't be
  decompressed: a TMX layer stays empty, `ZipUtils.InflateMemory` returns 0, and a particle
  system gets the default texture. The checksum used to go unchecked, so corrupt data became
  wrong tiles or pixels.
- A particle system whose embedded texture can't be decompressed or decoded gets the default
  texture, as when decoding throws. It used to be left without a texture, and debug builds
  failed an assertion.

### Documentation

- The docs site's API reference is rebuilt at each release again. The rebuild had failed at
  every release since 2.6.0.
- The instructions for building Mac Catalyst and tvOS from source (in `Directory.Build.props`)
  name the MonoGame fork's long-lived `cocos2d-mono` branch instead of a feature branch.

## 2.7.0 - 2026-10-16

The first nullable reference type annotations. The base nodes, input, layers and scenes,
actions, particles, sprites, textures and labels now say which of their members can be null,
so a project with nullable enabled is warned where it uses one without a check. Converting
them also turned up the long-standing bugs fixed below. The rest, including menus, tile
maps, the director and scheduler, the platform code, the extensions and Box2D, follows in
later 2.x releases.

### ⚠️ Upgrading

Bump the package reference to 2.7.0. Nothing stops compiling: apart from nullability, no
public API changed or went away since 2.6.2. Three things can still affect a game:

- **New warnings in projects that enable nullable.** Using a member that can be null without
  a check, such as `CCNode.Parent` or the result of `CCNode.GetChildByTag`, now raises a
  nullable warning (CS86xx). A build with `TreatWarningsAsErrors` fails on them until the
  code checks for null; `<WarningsNotAsErrors>nullable</WarningsNotAsErrors>` keeps them as
  warnings in the meantime. Projects without nullable don't get these warnings.
- **Some failures throw a more specific exception.** For example, several methods given a
  texture or font file that can't be loaded throw `ArgumentException`, and reversing an
  action that has no reverse throws `NotSupportedException`; both used to end in
  `NullReferenceException`. `CCEaseElastic.Reverse()` and `CCGridAction.Grid` throw
  `NotSupportedException` instead of returning null. Code that catches
  `NullReferenceException` from the engine, or checks for those nulls, should handle the new
  exceptions; Changed and Fixed list each one.
- **Some fixes change what existing code does.** Check code that worked around the old
  behavior:
  - `CCShuffleTiles` and `CCTurnOffTiles` follow their seed.
  - `CCMoveFrom` and `CCColorBlendAnimation` change their node, and `CCAccelDeccelAmplitude`
    animates the effect it wraps; none of them did before.
  - `Copy(zone)` on `CCScaleTo`, `CCScaleBy`, `CCReverseTime` and `CCOrbitCamera` fills the
    copy instead of overwriting the original, and a copied `CCCardinalSplineBy`,
    `CCCatmullRomTo` or `CCCatmullRomBy` keeps its type.
  - `CCLayerMultiplex` numbers a layer added after a tagged one consecutively.
  - `CCSpriteSheetCache.AddSpriteSheet` uses the stream or dictionary it's given.

### Changed

- **Nullable annotations for `CCNode`, `CCAtlasNode` and `CCTapNode`.** These are the first
  types converted to nullable reference types; more follow directory by directory through
  2.x. Projects with nullable enabled now see which members can be null:
  - `CCNode.Parent`, `Grid`, `Name`, `UserData`, `UserObject`
  - `CCNode.Children`, which is null until the first child is added
  - `CCNode.GetChildByTag`, which returns null for an unknown tag
  - `CCNode.RunActions`, which returns null when given no actions
  - `CCTapNode<T>.Data` and its handlers' `data` argument, which are `T?`

  This only adds warnings, and only in projects that enable nullable; nothing stops
  compiling.
- **Nullable annotations for the foundation types** (math, geometry, shared types, script
  support and audio). The visible changes:
  - `ICCCopyable.Copy` takes a nullable `zone`; the implementations already handle null.
  - `CCSimpleAudioEngine.PlayEffectHandled` returns `CCSoundHandle?`, as its documentation
    already said it could.
  - `CCScriptEngineManager.ScriptEngine` is nullable.
  - The geometry types' `Equals(object)` overrides accept null.
- **Nullable annotations for input handling** (the touch, keyboard and keypad dispatchers
  and the text input node). The visible changes:
  - `CCTouchDispatcher.FindHandler` returns `CCTouchHandler?`. It already returned null for
    a delegate that isn't registered.
  - `CCKeypadHandler.Delegate` is nullable: a handler created with `new` has no delegate
    until `InitWithDelegate`.
- **Nullable annotations for layers, scenes and transitions.** The visible changes:
  - `CCLayerMultiplex`'s `SwitchTo`, `SwitchToFirstLayer`, `SwitchToNextLayer`,
    `SwitchToPreviousLayer`, `SwitchToAndReleaseMe` and `ActiveLayer` return `CCLayer?`.
    They already returned null when there was no layer to show.
  - `CCLayerMultiplex.InAction`, `OutAction` and the constructors' action arguments are
    nullable.
  - Overrides of `CCTransitionScene.InitWithDuration(float, CCScene)` must set the in and
    out scenes, for example by calling the base method; the compiler now checks.
- **Nullable annotations for particles and grid effects.** The visible changes:
  - `CCParticleSystem.Texture` and `BatchNode` are nullable: a system has no texture until
    one is set, and a batch node only while it renders through one.
  - `CCParticleEmitterLight.OnUpdateParticle` is nullable; it's optional.
- **Nullable annotations for the core actions** (`CCAction`, `CCActionManager` and the
  instant actions). The visible changes:
  - `CCAction.Target` and `OriginalTarget` are nullable: an action has no target until it
    starts, and `Stop` clears `Target`.
  - `CCFiniteTimeAction.Reverse()` returns `CCFiniteTimeAction?`, since the base class has
    no reverse. Every engine action except `CCBRotateTo`, `CCBRotateXTo` and `CCBRotateYTo`
    overrides it with a non-null result.
  - `CCActionManager.GetAction` and `CCNode.GetAction` return `CCAction?`; they already
    returned null for an unknown tag.
  - `CCCallFuncO`'s callback takes `object?`, since its object can be null.

  Subclasses that override `Copy(ICCCopyable zone)` should declare `zone` nullable; the
  compiler now checks it.
- **Nullable annotations for the interval actions.** The visible changes:
  - `CCActionTween`'s five-argument constructor accepts a null callback, which then works
    like the four-argument one.
  - `CCParallel.Actions` is an empty array, not null, for a `CCParallel` made with the
    parameterless constructor.
- **Nullable annotations for the ease, camera, spline and progress actions.** The visible
  change: `CCEaseElastic.Reverse()` throws `NotSupportedException` instead of returning
  null. The base elastic ease has no curve of its own to reverse; `CCEaseElasticIn`,
  `CCEaseElasticOut` and `CCEaseElasticInOut` reverse as before.
- **Nullable annotations for the grid actions.** The visible changes:
  - `CCGridAction.Grid` throws `NotSupportedException` instead of returning null for a grid
    action that doesn't create a grid, so running one fails with that instead of
    `NullReferenceException`. `CCGrid3DAction` and `CCTiledGrid3DAction` create a grid, as
    before.
  - `CCShuffleTiles` and `CCTurnOffTiles` keep empty tile arrays, not null, until they
    start.
- **Nullable annotations for sprite frames, animations and their caches.** The visible
  changes:
  - `CCSpriteFrame.Texture` and `TextureFilename` are nullable, and so is the texture its
    constructors take: a frame made with the parameterless constructor has no texture.
  - `CCSpriteFrameCache.SpriteFrameByName`, `CCSpriteSheet.SpriteFrameByName` and its
    indexer, `CCSpriteSheetCache.SpriteSheetForKey`, and `CCAnimationCache.AnimationByName`
    and its indexer return null for an unknown name, as they already did.
  - `CCAnimationFrame.UserInfo` is nullable.
  - `CCSpriteFrameCache.pSharedSpriteFrameCache` is nullable. `SharedSpriteFrameCache`
    creates the cache on first use.
  - A `CCSpriteFrameCache` or `CCAnimationCache` made with `new` works before `Init`, which
    now only clears it. Both used to throw `NullReferenceException` until then.
- **Nullable annotations for sprites and sprite batch nodes.** The visible changes:
  - `CCSprite.Texture` and `BatchNode` are nullable, and so is the texture
    `InitWithTexture(texture, rect)` takes: a sprite can be made without a texture, and only
    a batched sprite has a batch node.
  - `ICCTextureProtocol.Texture` can read as null, as a sprite's or particle system's
    texture already could, but can't be set to null through the interface.
  - `CCMaskedSprite.CollisionMask` is nullable: a masked sprite made with the parameterless
    constructor has no mask.
- **Nullable annotations for textures.** The visible changes:
  - `CCTextureCache.AddImage`, `AddRawImage`, `TextureForKey` and its indexer return
    `CCTexture2D?`. They already returned null for a texture that can't be loaded or isn't
    cached. `AddImageAsync`'s callback is optional and can receive null for the same reason.
  - `CCTextureAtlas.Create(file, capacity)` returns null when the file can't be loaded.
  - `CCTexture2D.XNATexture`, `Name` and `OnReInit` are nullable: a texture that hasn't been
    created, or couldn't be recreated, has no XNA texture.
- **Nullable annotations for the core labels** (`CCLabelBMFont`, `CCBMFontConfiguration`,
  `CCLabelAtlas`, `CCLabelTTF` and `CCPixelLabel`). The visible changes:
  - `CCBMFontConfiguration.Create` and `CCLabelBMFont.FNTConfigLoadFile` return
    `CCBMFontConfiguration?`. They already returned null for a font file with no data.
  - `CCBMFontConfiguration.AtlasName` is nullable: it's null until a font file names its
    texture.
  - `CCLabelBMFont.FntFile` is nullable: a label made with the parameterless constructor has
    no font.
  - `CCPixelLabel.Text`, its constructors' `text` and `MeasureString` accept null, as they
    already did.

  Subclasses of `CCLabelBMFont` that override `InitWithString` should declare its text, font
  file and texture nullable; the compiler now checks it.
- **Nullable annotations for `CCLabel`.** `CCLabel.m_pTexture` and `m_pData`, the atlas the
  TTF labels share, are nullable: they're null until a label is given text or a font, and
  `CCLabelBMFont.FNTConfigRemoveCache` clears them.

### Fixed

- `CCNode.Compare` accepts null arguments, ordering them first as `IComparer<T>` allows,
  instead of throwing.
- `CCNode.SortAllChildren` and `UpdateZOrderRange` no longer throw on a node with no
  children.
- `CCTapNode.RefreshContentSize` sizes a node with no children to zero instead of throwing.
- Deserializing malformed node data throws an `InvalidDataException` that names the problem,
  instead of a null reference error.
- `CCPoint`, `CCSize` and `CCRect` `Equals(object)` return false for null or a value of
  another type. They used to throw `NullReferenceException` or `InvalidCastException`.
- `CCLightningTrack.GetPoint` no longer throws when a subclass overrides `CreateBolt`
  without calling the base method; it falls back to its older algorithm instead.
- `CCLightningTrack.GetPoint`'s fallback interpolates on the segment that contains the
  requested position. It used to skip that segment, returning a point on the next one or
  the end of the bolt.
- `CCTouchDispatcher.SetPriority` works during a touch dispatch. For a delegate added in
  the same dispatch, such as a popup menu opened from a menu callback, it no longer
  throws, and the priority applies when the delegate joins. Called from `TouchBegan` for
  a registered delegate, it no longer throws `InvalidOperationException`; the new order
  applies from the next touch. `UpdateGraphPriority` also reaches a delegate added in the
  same dispatch.
- `CCTouchDispatcher.SetPriority` and `UpdateGraphPriority` update both handlers of a
  delegate registered as both targeted and standard, instead of only the first.
- `CCTouchDispatcher.SetPriority` throws `ArgumentException` for a delegate that isn't
  registered, instead of `NullReferenceException`.
- A `CCTouchDispatcher` used before `Init()` no longer throws when delegates are added or
  removed.
- `CCLayerMultiplex.SwitchTo` returns null for a layer released by `SwitchToAndReleaseMe`
  instead of throwing, and switching away from a released active layer no longer throws.
- `CCParticleSystemQuad.SetDisplayFrame` takes the frame's texture on a system that has
  none, instead of throwing. Its texture check was inverted.
- Setting `CCParticleSystemQuad.Texture` to null clears the texture instead of throwing,
  as `CCParticleSystem` already did.
- `CCLayerMultiplex.SwitchToFirstLayer`, `SwitchToNextLayer` and `SwitchToPreviousLayer`
  work for a multiplex built from a layer list; they used to return null. They also skip
  layers released by `SwitchToAndReleaseMe` instead of showing nothing, and so does the
  layer a multiplex shows when it enters a scene.
- `CCLayerMultiplex.AddLayer` numbers layers consecutively. A layer added after a tagged
  one used to get an index one higher than expected.
- `CCLayerMultiplex.SwitchToAndReleaseMe` releases a tagged layer's tag as well as its
  index. Releasing the active layer itself now removes it and shows nothing, instead of
  leaving it on screen and still marked active.
- `CCMoveFrom`, `CCColorBlendAnimation`, `CCRotateAnimation` and `CCTimerAction` now set
  their target when they start. Before, the first two never changed their node,
  `CCRotateAnimation` threw `NullReferenceException` as soon as it ran, and the action
  manager couldn't remove any of them. `CCRotateAnimation` starts from `Rotation` when the
  node doesn't implement `ICCRotationAnimationGetter`.
- A `CCRepeat` around a `CCBlink` no longer throws `NullReferenceException` when it
  finishes. `CCRepeat` stops its inner action twice at the end, and `CCBlink.Stop`
  dereferenced the target the first stop had cleared.
- Reversing a `CCSequence`, `CCSpawn`, `CCRepeat`, `CCParallel` or `CCTargetedAction` whose
  part has no reverse throws `NotSupportedException` naming that action, instead of
  failing later with `NullReferenceException`.
- Reversing an ease action whose inner action has no reverse throws `NotSupportedException`
  naming that action, instead of `NullReferenceException`.
- Copying a `CCCardinalSplineBy`, `CCCatmullRomTo` or `CCCatmullRomBy` returns an action of
  the same type. It used to return a `CCCardinalSplineTo`, so a copied spline-by action moved
  the node to the spline's absolute points instead of relative to where it started.
- `Copy(zone)` on an interval action throws `InvalidCastException` for a zone of another
  type, as most already did. Some returned null and others threw `NullReferenceException`.
- `CCShuffleTiles` and `CCTurnOffTiles` use their seed, so the same seed gives the same tile
  order. `CCShuffleTiles` replaced the seed with a random number, and `CCTurnOffTiles`
  ignored it and threw for a negative seed other than -1. A seeded run no longer touches
  `CCRandom`, and a `CCTurnOffTiles` made without a seed still picks a new order each run.
- `CCScaleTo.Copy(zone)`, which `CCScaleBy` also uses, `CCReverseTime.Copy(zone)` and
  `CCOrbitCamera.Copy(zone)` fill the zone from the original. They used to copy the zone's
  values into the original.
- Copying a `CCReverseTime` copies its inner action, so the original and the copy can run
  at the same time on different nodes. They used to share it.
- `CCAccelDeccelAmplitude` updates its inner action, so the grid effect it wraps animates. It
  only set the effect's amplitude and never updated it, an omission cocos2d-x shares.
- `CCAccelAmplitude`, `CCAccelDeccelAmplitude` and `CCDeccelAmplitude` throw
  `InvalidCastException` when given an action that isn't an interval action, instead of
  `NullReferenceException` when they start.
- `CCSpriteSheetCache.AddSpriteSheet` builds the sheet from the stream or dictionary it's
  given. Those overloads used to ignore it and load a plist named after the cache key.
- `CCSpriteFrameCache` and `CCSpriteSheet` load a plist with no frames, or a SpriteKit plist
  with no images, as empty. They used to throw `NullReferenceException`.
- `CCSpriteFrameCache.RemoveSpriteFrameByName` removes a frame that has no alias instead of
  throwing `KeyNotFoundException`. Removing a frame also removes its aliases, so they don't
  find a frame added later under the same name.
- `CCSpriteFrameCache.RemoveSpriteFramesFromTexture` skips frames that have no texture, and
  `CCParticleSystemQuad.SetDisplayFrame` with such a frame clears the system's texture.
  Both used to throw `NullReferenceException`.
- `CCSprite.SortAllChildren` on a sprite with no children yet, `RemoveAllChildren` on a
  batched sprite with no children, and `IsSpriteFrameDisplayed` with no textures no longer
  throw `NullReferenceException`.
- `CCSpriteBatchNode.Compare` accepts null arguments, ordering them first as
  `CCNode.Compare` does, instead of throwing.
- `CCAnimate.Stop` no longer throws when the animation's `RestoreOriginalFrame` was turned on
  after the action started; there's no original frame to restore.
- `CCAnimation.AddSpriteFrameWithFileName`, `CCAtlasNode.InitWithTileFile`,
  `CCParticleBatchNode.InitWithFile` and `CCSpriteBatchNode`'s file constructors throw
  `ArgumentException` naming a texture file that can't be loaded, instead of
  `NullReferenceException`.
- `CCBMFontConfiguration` reads the last line of a font file that doesn't end with a
  newline. It used to throw `NullReferenceException`.
- `CCBMFontConfiguration` keeps the last character of a value that ends its line. It used
  to drop it when nothing followed, not even a carriage return: a line of just `char id=65`
  read as character 6.
- `CCBMFontConfiguration.CharacterSet` is empty, not null, for a font file with no data.
- `CCLabelBMFont.FNTConfigLoadFile` doesn't cache a font that fails to load, so loading it
  again under that name can succeed. It used to return null for that name from then on.
- A `CCLabelBMFont` with no font no longer throws `NullReferenceException` laying out its
  text once its `Dimensions` have a height.
- `CCLabelBMFont`'s font file constructors and its `FntFile` setter throw
  `ArgumentException` naming a font file that doesn't name a texture, or a texture that
  can't be loaded. They used to throw `NullReferenceException` or `ArgumentNullException`.
  `FntFile` also throws it for a font file with no data, and now checks the font before
  changing the label.
- `CCLabelAtlas.InitWithString(label, fntFile)`, which its two-argument constructor calls,
  throws `ArgumentException` for a file that isn't a property list dictionary, instead of
  `NullReferenceException`.
- A `CCLabel` drawn before any label has been given text or a font no longer throws
  `NullReferenceException`; there's no shared atlas to upload yet.

### Documentation

- `CONTRIBUTING.md` describes how the engine moves to nullable reference types: a file that
  starts with `#nullable disable` hasn't been converted yet, and converting one marks what
  can really be null instead of silencing warnings.

## 2.6.2 - 2026-10-13

A small release with no API changes and nothing to migrate: bump the package reference to
2.6.2. The packaged platforms behave as in 2.6.1, and Mac Catalyst and tvOS can now be
built from source.

### Added

- **Mac Catalyst and tvOS targets** (`net10.0-maccatalyst26.0` and `net10.0-tvos26.0`), for
  building the engine from source. MonoGame publishes no package for either platform, so
  both build against the project's MonoGame fork and aren't in the NuGet packages. The
  README's Platform support section has the build steps. On tvOS the engine runs the iOS
  code without a touch screen or accelerometer; the Siri Remote's selection arrives as
  gamepad input.

### Documentation

- The README describes platform support in three tiers: the platforms in the NuGet
  packages, the source-only Mac Catalyst and tvOS targets, and consoles for registered
  developers.
- The roadmap records the platform plan after the modernization: follow MonoGame's graphics
  backends, and move a platform into the packages once its MonoGame dependency can be
  restored from nuget.org and CI builds it. A new versioning section says baseline moves
  ship in minor releases and 3.0 will be an API-cleanup release.
- `CONTRIBUTING.md` describes how a release is tagged and published, and the rule that a
  package only carries a platform whose MonoGame dependency is on nuget.org.

### Changed (internal)

- Packages are published to nuget.org from a `v`-prefixed release tag, starting with
  `v2.6.2`, through nuget.org Trusted Publishing once a maintainer approves. Earlier
  releases keep their unprefixed tags.
- `dotnet pack` leaves out the source-only Mac Catalyst and tvOS targets, even on a Mac
  that builds them.
- Removed internal label code that nothing called: `CCLabelUtilities`' Skia and GDI paths.

## 2.6.1 - 2026-10-06

A small patch release: two changes to how `CCLabel` draws text on Linux and macOS. No API
changes and nothing to migrate — bump the package reference to 2.6.1.

### Fixed

- **`CCLabel` on Linux and macOS** now disposes the native Skia canvas and font it creates
  each time a label redraws its text, instead of leaving them for the garbage collector.

### Changed

- The Linux/macOS label backend moved off SkiaSharp's deprecated `SKPaint` text APIs onto
  `SKFont`. Rendering is unchanged, and the engine now builds with no obsolete-API
  warnings, ahead of the old APIs' eventual removal upstream.

Other platforms are unaffected: Windows draws labels with GDI, and Android and iOS use
their platform text renderers.

### Documentation

- Added `CONTRIBUTING.md` with the working conventions shared across the Cocos2D-Mono
  repositories: branching and pull requests, how changes are verified, API stability, and
  how releases are cut.

## 2.6.0 - 2026-07-28

The platform-line release: **.NET 10 + MonoGame 3.8.5**. No engine API changes — scenes,
nodes, actions, and every public type behave exactly as they did on 2.5.12.

### ⚠️ Migration (one step)

Retarget your game project to .NET 10 and bump the package reference to 2.6.0:

| Your target | New TFM |
|---|---|
| Desktop (DesktopGL) | `net10.0` |
| WindowsDX | `net10.0-windows7.0` |
| Android | `net10.0-android36.0` |
| iOS | `net10.0-ios26.0` (note Apple's version-numbering jump — the .NET 10 iOS workload ships 26.x bindings) |

The .NET 10 SDK is required to build. The MonoGame 3.8.5 move rides along transparently —
no code changes.

### Changed

- **MonoGame 3.8.4.1 → 3.8.5** — MonoGame's major restructuring release (new native core,
  ARM64 support, Vulkan/Direct3D 12 backends in preview). The engine continues to ship on
  the DesktopGL and WindowsDX backends; the new preview backends are not consumed yet.
- **.NET 9 → .NET 10** across every target — .NET 9 is an STS release past its support
  window; 2.6.0 puts the engine on the current LTS.
- Migrated off MonoGame-obsoleted APIs (`GraphicsDevice.DrawIndexedPrimitives` legacy
  overload, `Keyboard.GetState(PlayerIndex)`) — no behavior change, and the engine is
  clean ahead of their eventual removal upstream.

### Validation

Full pass on the new stack: all four TFMs + Box2D compile clean, 132 unit tests, the MGCB
content build, and an interactive test-app pass (sprites, particles, every label backend,
tilemaps, draw nodes, transitions, input, audio, Box2D testbed) on both desktop backends.

## 2.5.12 - 2026-07-23

A bug-fix release. Consumer-visible behavior fixes to actions, menu items, and text
fields, plus a buffer-leak fix and the completion of the internal private-field naming
modernization (no public API change).

### Fixed

- **Instant action copy constructors** — `CCFlipX`, `CCFlipY`, and `CCPlace` now preserve
  their state when copied (e.g. via `Copy`) instead of copying default values.
- **`CCCallFuncN.InitWithTarget`** now returns `true` on success, matching
  `CCCallFuncO.InitWithTarget` (previously returned `false`).
- **`CCMenuItemSprite`** — assigning `null` to `NormalImage`, `SelectedImage`, or
  `DisabledImage` now clears the image instead of throwing `NullReferenceException`.
- **`CCTextFieldTTF`** — auto-edit touch handling re-registers correctly after toggling
  `ReadOnly` / `AutoEdit`; a field returned to editable is touch-interactive again.
- **`CCRawList<T>`** — `RemoveRange` no longer corrupts the list when the removed range is
  followed by `1..rangeCount` surviving elements (the shift was skipped and the survivors
  zeroed — visible as vertex corruption when removing middle segments from draw nodes).
  Also reworked pooled-buffer rent/return handling and fixed a tail-clear buffer leak.

### Changed (internal)

- Completed the private-field naming modernization: every private Hungarian `m_*` field
  across the library is now `_camelCase`. No public, protected, or internal API change.

## 2.5.11 - 2026-07-10

The debut of the **consolidated NuGet package line**. The build was collapsed from ~30
per-platform projects into three multi-targeted packages, so the twelve per-platform
packages are replaced by three that each cover every platform. Runtime behavior matches
2.5.10 plus the fixes below; the .NET 10 / MonoGame 3.8.5 upgrade continues on the `2.6.0`
line.

### 📦 Packages — new IDs (migration required)

The per-platform packages are retired (2.5.10 was their final release). Replace your
reference with one of:

| New package | Replaces | Use when |
|---|---|---|
| `Cocos2D-Mono` | `Cocos2D-Mono.{DesktopGL,Windows,Linux,macOS,Android,iOS}` | The engine, with the MonoGame content-pipeline (MGCB) build task. |
| `Cocos2D-Mono.Core` | `Cocos2D-Mono.Core.{…}` | Same engine without the MGCB dependency. |
| `Cocos2D-Mono.Box2D` | (was bundled) | Box2D physics port (also flows transitively through the above). |

Each package multi-targets DesktopGL (Windows/Linux/macOS), WindowsDX, Android, and iOS;
the correct target framework is selected automatically. UWP / Xbox-UWP remains in the
separate [Cocos2D-Mono.UWP](https://github.com/Cocos2D-Mono/Cocos2D-Mono.UWP) repo.

### ⚠️ Breaking / migration

- **Assembly renamed** `Cocos2D.dll` → `Cocos2DMono.dll` (matching the product name). The
  **namespace is unchanged (`Cocos2D`)**, so source and NuGet-resolved references need no
  change; only by-name `<Reference>` entries or `Assembly.Load("Cocos2D")` / reflection by
  assembly name are affected.
- **OpenTK is no longer a dependency.** It was referenced but unused (its only consumer was
  a long-dead GL-extensions probe). Consumers who relied on the transitive OpenTK reference
  (uncommon) should add their own.

### Added

- `ICCUserDefaultStorage` + the settable `CCUserDefault.Storage` — a pluggable backend for
  where `CCUserDefault` persists its settings file (file on desktop, isolated storage
  elsewhere by default). Enables custom stores on platforms without a writable file system.

### Fixed / changed (internal)

- `CCAccelerometer`'s platform guard now states its intent (`ANDROID || IOS`) instead of a
  "not desktop" exclusion; removed dead `WINDOWS_PHONE8` code.
- `CCRawList<T>` clears returned pooled buffers unconditionally on .NET Framework targets
  (which lack `RuntimeHelpers.IsReferenceOrContainsReferences`).
- Modernized C#: file-scoped namespaces repo-wide; private fields adopt `_camelCase` in the
  denshion and misc_nodes subsystems (ongoing, internal-only).

## 2.5.10 - 2026-06-15

A modernization and hardening pass on the current runtime (.NET 9 / MonoGame 3.8.4.1).
It is almost entirely internal cleanup, correctness fixes, and removal of long-dead
platform code — no new public API. The .NET 10 / MonoGame 3.8.5 upgrade continues
separately on the `2.6.0` line and will ship once MonoGame 3.8.5 is stable.

### ⚠️ Breaking
- Removed the custom array pool `Cocos2D.ArrayPool<T>`. `CCRawList<T>` now pools through
  `System.Buffers.ArrayPool<T>.Shared`, and its public `UseArrayPool` option is unchanged.
  Code that referenced `Cocos2D.ArrayPool<T>` directly (uncommon) should switch to
  `System.Buffers.ArrayPool<T>`.

### Fixed
- `CCDirector.SharedDirector` lazy initialization is now thread-safe. Previously a race
  during concurrent first access could expose a partially-initialized director (a node
  built on another thread could cache a null action manager and throw).
- `CCInputState` now receives the correct per-frame delta time. It was passed
  `1 / ElapsedGameTime.Milliseconds` (the 0–999 millisecond component, inverted), which
  produced wrong values and `Infinity` when the component was 0.
- `CCTouchDelegate.DoesScriptHandlerExist` no longer throws `KeyNotFoundException` for an
  unregistered event type; it returns `false`.
- `CCRawList<T>.PackToCount` keeps the pooled buffer correctly owned and never leaves a
  zero-length backing array (which `Add`'s doubling growth could not expand).

### Performance
- `CCRawList<T>` array pooling is now backed by `System.Buffers.ArrayPool<T>` — about 21%
  faster with near-zero allocation on the pooled path.

### Removed (dead code)
- All legacy dead-platform conditional code: `WINDOWS_PHONE`, `XBOX`, `XBOX360`, `PSM`,
  `WP8`, `SILVERLIGHT`, `PCL`, and `NETFX_CORE` / `WINRT` / `WINDOWS_UWP` (UWP support is
  maintained in its own package).
- Dead files `Tuple.cs` and `b2FlagExtensions.cs`.
- Non-generic `System.Collections` usage (`ArrayList` / `Hashtable`) replaced with generics.

### Internal
- Added a unit-test suite (geometry, color, node, actions, scheduler, `CCRawList`) and a
  BenchmarkDotNet project for the perf-sensitive paths.
- Added an `.editorconfig` formatting and C# style baseline.
