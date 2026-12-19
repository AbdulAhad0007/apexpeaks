// Six distinct off-road vehicles with upgrade stats and paint presets

export const PAINT_COLORS = [
  { name: 'Blaze Red',    hex: 0xe11d48 },
  { name: 'Glacier Blue', hex: 0x0284c7 },
  { name: 'Apex Yellow',  hex: 0xeab308 },
  { name: 'Forest Green', hex: 0x16a34a },
  { name: 'Stealth Dark', hex: 0x334155 },
  { name: 'Desert Sand',  hex: 0xd97706 },
];

export const VEHICLES = [
  {
    id: 'trail_suv',
    name: 'Trail SUV',
    category: 'Off-Road SUV',
    unlockCost: 0,
    defaultColor: 0xe11d48,
    wheelBase: 3.1,
    wheelRadius: 0.56,
    bodyLength: 4.3,
    bodyHeight: 1.05,
    cabinLength: 2.2,
    cabinHeight: 0.78,
    cabinOffset: -0.25,
    stats: {
      power: 28,
      torque: 30,
      grip: 1.05,
      suspension: 1.0,
      weight: 1.0,
      fuelCap: 100,
      nitroPower: 18,
      maxSpeed: 34,
    },
  },
  {
    id: 'dune_buggy',
    name: 'Dune Buggy',
    category: 'Rally Buggy',
    unlockCost: 450,
    defaultColor: 0xeab308,
    wheelBase: 2.95,
    wheelRadius: 0.52,
    bodyLength: 3.8,
    bodyHeight: 0.7,
    cabinLength: 1.5,
    cabinHeight: 0.72,
    cabinOffset: -0.1,
    stats: {
      power: 33,
      torque: 28,
      grip: 1.02,
      suspension: 1.25,
      weight: 0.78,
      fuelCap: 88,
      nitroPower: 22,
      maxSpeed: 40,
    },
  },
  {
    id: 'monster_truck',
    name: 'Titan Monster',
    category: 'Monster Truck',
    unlockCost: 900,
    defaultColor: 0x0284c7,
    wheelBase: 3.55,
    wheelRadius: 0.88,
    bodyLength: 4.8,
    bodyHeight: 1.15,
    cabinLength: 2.1,
    cabinHeight: 0.85,
    cabinOffset: 0.1,
    stats: {
      power: 38,
      torque: 42,
      grip: 1.22,
      suspension: 1.4,
      weight: 1.35,
      fuelCap: 115,
      nitroPower: 20,
      maxSpeed: 36,
    },
  },
  {
    id: 'classic_4x4',
    name: 'Summit 4x4',
    category: 'Classic 4x4',
    unlockCost: 1350,
    defaultColor: 0x16a34a,
    wheelBase: 3.0,
    wheelRadius: 0.62,
    bodyLength: 4.1,
    bodyHeight: 1.08,
    cabinLength: 2.35,
    cabinHeight: 0.88,
    cabinOffset: -0.2,
    stats: {
      power: 34,
      torque: 38,
      grip: 1.18,
      suspension: 1.15,
      weight: 1.08,
      fuelCap: 110,
      nitroPower: 19,
      maxSpeed: 35,
    },
  },
  {
    id: 'expedition_rig',
    name: 'Nomad Rig',
    category: 'Expedition Truck',
    unlockCost: 1950,
    defaultColor: 0xd97706,
    wheelBase: 3.85,
    wheelRadius: 0.72,
    bodyLength: 5.4,
    bodyHeight: 1.3,
    cabinLength: 3.4,
    cabinHeight: 1.02,
    cabinOffset: -0.2,
    stats: {
      power: 41,
      torque: 46,
      grip: 1.26,
      suspension: 1.22,
      weight: 1.45,
      fuelCap: 145,
      nitroPower: 22,
      maxSpeed: 37,
    },
  },
  {
    id: 'apex_proto',
    name: 'Apex Prototype',
    category: 'Special Event',
    unlockCost: 2800,
    defaultColor: 0x334155,
    wheelBase: 3.3,
    wheelRadius: 0.66,
    bodyLength: 4.6,
    bodyHeight: 0.85,
    cabinLength: 1.9,
    cabinHeight: 0.65,
    cabinOffset: -0.15,
    stats: {
      power: 48,
      torque: 48,
      grip: 1.34,
      suspension: 1.45,
      weight: 0.92,
      fuelCap: 130,
      nitroPower: 28,
      maxSpeed: 46,
    },
  },
];

export const UPGRADE_DEFS = [
  { key: 'engine',     label: 'Engine',     maxLevel: 5, baseCost: 120, costStep: 110 },
  { key: 'suspension', label: 'Suspension', maxLevel: 5, baseCost: 100, costStep: 95  },
  { key: 'tires',      label: 'Tires',      maxLevel: 5, baseCost: 110, costStep: 100 },
  { key: 'nitro',      label: 'Nitro',      maxLevel: 5, baseCost: 130, costStep: 115 },
  { key: 'fuel',       label: 'Fuel Tank',  maxLevel: 5, baseCost: 90,  costStep: 85  },
];

export function getUpgradeCost(def, currentLevel) {
  return def.baseCost + currentLevel * def.costStep;
}

export function computeEffectiveStats(vehicle, upgrades) {
  const u = upgrades || {};
  const eng = u.engine || 0;
  const sus = u.suspension || 0;
  const tir = u.tires || 0;
  const nit = u.nitro || 0;
  const fue = u.fuel || 0;

  return {
    power:      vehicle.stats.power * (1 + eng * 0.12),
    torque:     vehicle.stats.torque * (1 + eng * 0.10),
    maxSpeed:   vehicle.stats.maxSpeed * (1 + eng * 0.08),
    suspension: vehicle.stats.suspension * (1 + sus * 0.10),
    grip:       vehicle.stats.grip * (1 + tir * 0.10),
    nitroPower: vehicle.stats.nitroPower * (1 + nit * 0.16),
    fuelCap:    vehicle.stats.fuelCap * (1 + fue * 0.18),
    weight:     vehicle.stats.weight,
  };
}
