# Pictures of the ground without the engine

`Program.cs` is a small console program that draws a world's ground from the game's own terrain rules
(`PlanetTerrain`, the same code the game runs), so the shape and colour of the land can be judged where there
is no Unity Editor. It also measures what the ground costs to work out.

    cd tools/terrain_view
    dotnet run -c Release -- shot Earth 28 90 20 90 -2 earth.ppm
    dotnet run -c Release -- globe Mars 30 30 mars.ppm
    dotnet run -c Release -- land Earth
    dotnet run -c Release -- stats Mars
    dotnet run -c Release -- cost
    dotnet run -c Release -- bench

- `shot <body> <latitude> <longitude> <metres above the ground> <heading> <pitch> <out.ppm> [seed] [sun height] [sun bearing]`:
  a view from a place. Heading is in degrees from north; pitch is measured from the horizon (these worlds are
  small, so the horizon lies well below level).
- `globe <body> <latitude> <longitude> <out.ppm> [seed]`: the whole body from space.
- `land <body>`: a map in letters of where the sea, lowland, hills and high ground are, for choosing a place.
- `sand <body> [seed] [from latitude]`: places just inside the edge of a world's sand (where the Ambusher lives and
  the ripples are drawn) and the heading across it, to point a `shot` at; the search starts 60 degrees south unless
  a latitude is given.
- `stats <body>`: how high the ground goes, how much is level enough to land on and how much is cliff.
- `cost`: what one height question and one colour question cost, the quickest of five goes.
- `bench`: how long whole ground tiles take.

Pictures are written as `.ppm`; most picture programs open them (`python3 -c "from PIL import Image; Image.open('earth.ppm').save('earth.png')"`).

## What the pictures are, and are not

They are **not Unity screenshots**. The land's shape and its colours are the game's own rules, and the fine
relief the ground shader adds near the eye (grit, stones, hummocks; on the dunes' sand no stones and the wind's
ripples) is drawn by `GroundRelief` (`Planets/GroundRelief.cs`), which holds the sums of `OA_Ground` in
`OA_Terrain.shader` (set `OA_RELIEF=0` to leave it out, `OA_SAND=0` to draw sand as it was before Ralph loop pass 18,
with stones and no ripples). The light is simpler than the game's (a plain sun, sky
light, a cast shadow and haze), there is no bloom or tone mapping, colour is worked out at every dot where the
game works it out at every corner of its ground tiles, and trees, rocks, water waves, bases and weather are not
drawn. Use them to compare one version of the ground with another, not to promise how the game looks.

If `OA_Ground` in the shader changes, change `GroundRelief` with it (the rule tests `GroundReliefTests` compare their
numbers); this tool follows by itself.

## Light and shadow trials

    OA_LIGHT=game OA_PROPS=1 OA_SS=2 dotnet run -c Release -- shot Earth -4 -156 1.9 90 5 before.ppm 1 11 205
    OA_LIGHT=new  OA_PROPS=1 OA_SS=2 dotnet run -c Release -- shot Earth -4 -156 1.9 90 5 after.ppm 1 11 205
    dotnet run -c Release -- flat Moon

- `OA_LIGHT=game` lights the ground with a copy of the game's earlier sum (nothing casts a shadow, light wraps
  round); `OA_LIGHT=new` uses the game's real light (`GroundLight`, the same sums as `OA_LightAt`) with cast
  shadows. With neither set the tool's own older, simpler light is used.
- `OA_PROPS=1` stands stand-in shapes in front of the eye (boulders, a figure, a lander) so something casts.
  They are balls and rods, not the game's models.
- `OA_SS=2` works the picture out at twice the size and shrinks it, which smooths it.
- `flat <body>` lists open, level places with hills in view: somewhere to stand.

The shadow's soft edge here comes from four looks toward the Sun; the game's comes from URP's shadow picture, so
edges, reach (70 m in the game) and crispness will differ.

## The launch's heat shimmer

    dotnet run -c Release -- shimmer seat pics 1 30
    ffmpeg -framerate 15 -i pics/seat_f%03d.ppm -c:v libx264 -crf 12 -pix_fmt yuv420p seat.mp4

- `shimmer <seat|down|left|right|foot> <out folder> [seed] [frames]` stands the lander on the pad at Earth's
  launch site (`LaunchSite.Find`, facing north as `LaunchBase` stands it) with the air under it at full heat, and
  draws it at the Deck's 1280 x 800 from the pilot's seat (`seat`, eyes front; `down`, looking out and down), from
  a pole camera whose picture fills the view (`left`, `right`) or 14 m off on foot (`foot`). The views and fields
  of view are `HeatShimmerTests`' own, and so is each view's share of the bend (`HeatShimmer.Uniforms` with the
  eye: from outside the cabin `outsideShare` of it). On foot the air is as a landing leaves it by the time
  someone can be down the lift (about a quarter of full heat, the tests' `OnFootHeat`): the engines never blast
  with nobody aboard. Full heat is more than a real lift-off reaches (the rule test
  `AtARealLiftOff_TheSeatSeesItAsTheShipLeaves_...` follows one): these are the most it can do.
- The view is drawn once (the ground; balls and rods standing in for the pad, its tower and the lander; the cabin
  as flat colours), then bent frame by frame by `HeatShimmer.Bend`, the shader's own sums in C#: each pixel takes
  its colour from where its bent line lands, blended between pixels as the scene's colour copy is read, and never
  from something nearer (`HeatShimmer.TakesFrom`, against the nearest pixel's depth, as the depth copy is read).
  Frames are 1/15 s apart and the ripples rise as `HeatShimmer.Tick` scrolls them.
- It writes `<view>_plain.ppm`, the frames `<view>_f000.ppm` on, and `<view>_bend.ppm` (where it bends: the most
  each pixel moved over the frames, from deep red at a twentieth of a pixel to pale yellow at 3 px and more, over
  the picture dimmed), and prints how far pixels moved and the 640 x 400 box that moved most (for a cropped GIF).

Flames, smoke, grit, the launch's light and the shake are not drawn, so this shows only what the shimmer does to
the picture. It is not a Unity screenshot either: the game bends whatever its cameras really drew.
