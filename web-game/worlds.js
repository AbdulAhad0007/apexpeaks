// Six unique worlds for Apex Peaks
// Each world has its own terrain generation profile, surface physics, lighting, weather, and props.

export const SURFACES = {
  snow:     { name: 'Snow',     grip: 0.78, drag: 0.018, color: '#eef4fa' },
  ice:      { name: 'Ice',      grip: 0.42, drag: 0.004, color: '#b7e3f7' },
  mud:      { name: 'Mud',      grip: 0.56, drag: 0.045, color: '#5c4028' },
  grass:    { name: 'Grass',    grip: 0.92, drag: 0.015, color: '#4d7a38' },
  sand:     { name: 'Sand',     grip: 0.68, drag: 0.036, color: '#d49a6a' },
  rock:     { name: 'Rock',     grip: 1.05, drag: 0.010, color: '#6b6d72' },
  basalt:   { name: 'Basalt',   grip: 0.95, drag: 0.014, color: '#3b3538' },
  wetRock:  { name: 'Wet Rock', grip: 0.72, drag: 0.012, color: '#55666e' },
  gravel:   { name: 'Gravel',   grip: 0.88, drag: 0.016, color: '#8a8275' },
};

export const WORLDS = [
  {
    id: 'alpine',
    name: 'Alpine Frontier',
    subtitle: 'Snowy peaks & frozen lakes',
    unlockCost: 0,
    length: 1200,
    surface: 'snow',
    altSurface: 'ice',
    weather: 'snow',
    weatherLabel: 'Snowstorm',
    gripMultiplier: 0.9,
    skyTop: 0x3b6fa0,
    skyBottom: 0xdcebf7,
    fogColor: 0xcfe0ef,
    fogDensity: 0.0055,
    sunColor: 0xfff5e6,
    sunIntensity: 1.4,
    ambientColor: 0x8fb4d9,
    groundColor: 0xeef4fa,
    groundSideColor: 0x4b5c6e,
    propType: 'pine',
    accentColor: '#38bdf8',
    badge: 'WORLD 1',
    heightFn: (x) => {
      if (x < 25) return 0;
      const t = x - 25;
      return (
        Math.sin(t * 0.045) * 4.2 +
        Math.sin(t * 0.11) * 1.9 +
        Math.cos(t * 0.022) * 5.0 +
        Math.min(t * 0.025, 22)
      );
    },
  },
  {
    id: 'jungle',
    name: 'Lost Jungle',
    subtitle: 'Muddy trails & tropical rain',
    unlockCost: 300,
    length: 1350,
    surface: 'mud',
    altSurface: 'grass',
    weather: 'rain',
    weatherLabel: 'Heavy Rain',
    gripMultiplier: 0.82,
    skyTop: 0x20403a,
    skyBottom: 0x8cb3a4,
    fogColor: 0x5c8070,
    fogDensity: 0.0072,
    sunColor: 0xe6ffe6,
    sunIntensity: 1.0,
    ambientColor: 0x4a7a62,
    groundColor: 0x3f6b32,
    groundSideColor: 0x4d3724,
    propType: 'palm',
    accentColor: '#22c55e',
    badge: 'WORLD 2',
    heightFn: (x) => {
      if (x < 25) return 0;
      const t = x - 25;
      return (
        Math.sin(t * 0.06) * 3.8 +
        Math.sin(t * 0.16) * 2.2 +
        Math.cos(t * 0.028) * 3.2 +
        Math.min(t * 0.018, 16)
      );
    },
  },
  {
    id: 'desert',
    name: 'Red Desert',
    subtitle: 'Towering dunes & canyon winds',
    unlockCost: 700,
    length: 1500,
    surface: 'sand',
    altSurface: 'rock',
    weather: 'sand',
    weatherLabel: 'Sandstorm',
    gripMultiplier: 0.86,
    skyTop: 0x9c4d2e,
    skyBottom: 0xf4c089,
    fogColor: 0xd99b66,
    fogDensity: 0.0068,
    sunColor: 0xffd2a1,
    sunIntensity: 1.7,
    ambientColor: 0xb8764f,
    groundColor: 0xd98a52,
    groundSideColor: 0x7d3f22,
    propType: 'cactus',
    accentColor: '#f97316',
    badge: 'WORLD 3',
    heightFn: (x) => {
      if (x < 25) return 0;
      const t = x - 25;
      return (
        Math.sin(t * 0.05) * 6.5 +
        Math.sin(t * 0.13) * 1.4 +
        Math.cos(t * 0.018) * 4.5 +
        Math.min(t * 0.022, 20)
      );
    },
  },
  {
    id: 'volcanic',
    name: 'Volcanic Ridge',
    subtitle: 'Basalt climbs & falling ash',
    unlockCost: 1200,
    length: 1650,
    surface: 'basalt',
    altSurface: 'rock',
    weather: 'ash',
    weatherLabel: 'Ash Fall',
    gripMultiplier: 0.94,
    skyTop: 0x1a0e10,
    skyBottom: 0x6e281e,
    fogColor: 0x4a201c,
    fogDensity: 0.008,
    sunColor: 0xff6e40,
    sunIntensity: 1.2,
    ambientColor: 0x5c2c24,
    groundColor: 0x3b3335,
    groundSideColor: 0x1f181a,
    propType: 'lavaRock',
    accentColor: '#ef4444',
    badge: 'WORLD 4',
    heightFn: (x) => {
      if (x < 25) return 0;
      const t = x - 25;
      return (
        Math.sin(t * 0.055) * 5.8 +
        Math.sin(t * 0.19) * 2.6 +
        Math.cos(t * 0.025) * 4.0 +
        Math.min(t * 0.032, 30)
      );
    },
  },
  {
    id: 'coastal',
    name: 'Coastal Wilderness',
    subtitle: 'Sea cliffs & ocean spray',
    unlockCost: 1800,
    length: 1700,
    surface: 'wetRock',
    altSurface: 'sand',
    weather: 'rain',
    weatherLabel: 'Sea Mist',
    gripMultiplier: 0.88,
    skyTop: 0x1e4d6b,
    skyBottom: 0x9bd0e0,
    fogColor: 0x89b8c9,
    fogDensity: 0.006,
    sunColor: 0xfff8e7,
    sunIntensity: 1.45,
    ambientColor: 0x6e9db0,
    groundColor: 0x66787a,
    groundSideColor: 0x3c4a4d,
    propType: 'rockArch',
    accentColor: '#06b6d4',
    badge: 'WORLD 5',
    heightFn: (x) => {
      if (x < 25) return 0;
      const t = x - 25;
      return (
        Math.sin(t * 0.048) * 5.2 +
        Math.sin(t * 0.14) * 2.0 +
        Math.cos(t * 0.02) * 5.5 +
        Math.min(t * 0.026, 24)
      );
    },
  },
  {
    id: 'highlands',
    name: 'Forgotten Highlands',
    subtitle: 'Forest roads & golden hills',
    unlockCost: 2500,
    length: 1900,
    surface: 'gravel',
    altSurface: 'grass',
    weather: 'clear',
    weatherLabel: 'Golden Hour',
    gripMultiplier: 1.0,
    skyTop: 0x2c4870,
    skyBottom: 0xf0c27b,
    fogColor: 0xd9b894,
    fogDensity: 0.0042,
    sunColor: 0xffd591,
    sunIntensity: 1.6,
    ambientColor: 0x9e8c78,
    groundColor: 0x6d7d47,
    groundSideColor: 0x544533,
    propType: 'pine',
    accentColor: '#eab308',
    badge: 'WORLD 6',
    heightFn: (x) => {
      if (x < 25) return 0;
      const t = x - 25;
      return (
        Math.sin(t * 0.04) * 6.0 +
        Math.sin(t * 0.12) * 2.4 +
        Math.cos(t * 0.017) * 6.0 +
        Math.min(t * 0.028, 28)
      );
    },
  },
];
