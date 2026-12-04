// C# kayıtlarının aynası (src/RobotArm.Simulation). Adlar sunucunun yazdığı JSON adlarıdır (camelCase), enum'lar sayı
// olarak gider, bütün değerler SI birimindedir. Elle ad uydurulmaz: GET /api/simulation/defaults çıktısından kopyalanır.
// tests/RobotArm.Api.Tests/TypeScriptMirrorTests.cs bu dosyayı C# kayıtlarıyla alan alan karşılaştırır.

/** 0: açık çevrim, 1: kapalı çevrim */
export type LoopMode = 0 | 1

/** 0: Euler, 1: Heun, 2: RK4, 3: Dormand–Prince */
export type SolverType = 0 | 1 | 2 | 3

/** 0: Dünya, 1: Ay, 2: Mars, 3: yüksek g, 4: yörünge, 5: özel g */
export type EnvironmentType = 0 | 1 | 2 | 3 | 4 | 5

/** 0: PID, 1: CT, 2: STSMC, 3: FF-STSMC, 4: PD+G, 5: PS-STSMC */
export type ControllerType = 0 | 1 | 2 | 3 | 4 | 5

/** 0: ideal tork, 1: motor */
export type ActuatorType = 0 | 1

/**
 * 0: eklem basamağı, 1: beşinci derece, 2: Kartezyen hedef, 3: çember, 4: A→B taşıma, 5: çizim, 6: basket,
 * 7: kutuya bırakma, 8: engel, 9: yığma, 10: reçel, 11: kapı. On ikisi de web sürümünde var.
 */
export type TaskKind = 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11

/** 0: yatay, 1: düşey */
export type CirclePlaneType = 0 | 1

/** 0: kare, 1: üçgen, 2: yıldız, 3: yazı, 4: serbest çizim */
export type DrawingShapeType = 0 | 1 | 2 | 3 | 4

/**
 * 0: blok, 1: hedef alanı, 2: kutu, 3: engel, 4: kavanoz, 5: bant, 6: koli, 7: kalem, 8: top, 9: pota, 10: file,
 * 11: kapı, 12: müşteri, 13: yol, 14: kaide, 15: zil, 16: kalem izi. Çizgi türleri (10, 13, 16) pointsM taşır.
 */
export type SceneObjectType = 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 | 13 | 14 | 15 | 16

/** 0: tork (N·m), 1: gerilim (V) */
export type InputType = 0 | 1

/** 0: sabit, 1: basamak, 2: sinüs */
export type SignalShape = 0 | 1 | 2

/** 0: ideal, 1: enkoder */
export type SensorType = 0 | 1

export interface PidSettings {
  kpNmPerRad: number[]
  kiNmPerRadS: number[]
  kdNmSPerRad: number[]
}

export interface ComputedTorqueSettings {
  kpPerS2: number[]
  kdPerS: number[]
  predictHalfSample: boolean
}

export interface SuperTwistingSettings {
  lambdaPerS: number[]
  k1: number[]
  k2RadPerS3: number[]
  predictHalfSample: boolean
}

export interface PdGravitySettings {
  kpNmPerRad: number[]
  kdNmSPerRad: number[]
  gravityFeedForward: boolean
}

export interface PayloadSignatureSettings {
  lambdaPerS: number[]
  k1: number[]
  k2RadPerS3: number[]
  riseTimeS: number
  fallTimeS: number
  filterTimeS: number
  maxPayloadKg: number
  minSignatureNmPerKg: number
  startAtMax: boolean
  fuzzyEnabled: boolean
  bumplessTransfer: boolean
}

export interface ReferenceSettings {
  targetQRad: number[]
  targetPosM: number[]
  pitchRad: number
  elbowUp: boolean
  startTimeS: number
  motionDurationS: number
}

export interface CircleSettings {
  centerM: number[]
  radiusM: number
  plane: CirclePlaneType
  periodS: number
  approachS: number
  rampS: number
  pitchRad: number
  elbowUp: boolean
}

export interface PickPlaceSettings {
  blockMassKg: number
  blockStartXyM: number[]
  approachS: number
}

export interface DrawingSettings {
  shape: DrawingShapeType
  text: string
  sketchXyM: number[][]
  approachS: number
}

export interface BasketballSettings {
  hoopDistanceM: number
  hoopHeightM: number
  ballMassKg: number
  approachS: number
}

export interface BoxDropSettings {
  blockMassKg: number
  blockStartXyM: number[]
  pedestalM: number
  approachS: number
}

export interface ObstacleSettings {
  blockMassKg: number
  heightM: number
  avoid: boolean
  approachS: number
}

export interface StackSettings {
  blockMassKg: number
  approachS: number
}

export interface JamPackingSettings {
  jarMassKg: number
  beltSpeedMps: number
  approachS: number
}

export interface DoorSettings {
  autoPressS: number
  customerCount: number
  approachS: number
}

export interface TaskSettings {
  circle: CircleSettings
  pickPlace: PickPlaceSettings
  drawing: DrawingSettings
  basketball: BasketballSettings
  boxDrop: BoxDropSettings
  obstacle: ObstacleSettings
  stack: StackSettings
  jamPacking: JamPackingSettings
  door: DoorSettings
}

export interface JointSignal {
  shape: SignalShape
  amplitudeNmOrV: number
  stepTimeS: number
  frequencyHz: number
}

export interface SensorSettings {
  type: SensorType
  encoderCountsPerRev: number
  noiseStdRad: number
  noiseSeed: number
}

export interface RobotArmParameters {
  loopMode: LoopMode
  solver: SolverType
  stepS: number
  relativeTolerance: number
  absoluteTolerance: number
  sampleTimeS: number
  outputIntervalS: number
  durationS: number
  speedFactor: number
  environment: EnvironmentType
  customGravityMps2: number
  payloadKg: number
  q0Rad: number[]
  qDot0RadPerS: number[]
  inputType: InputType
  inputs: JointSignal[]
  controller: ControllerType
  pid: PidSettings
  computedTorque: ComputedTorqueSettings
  superTwisting: SuperTwistingSettings
  feedForwardSuperTwisting: SuperTwistingSettings
  pdGravity: PdGravitySettings
  payloadSignature: PayloadSignatureSettings
  estimatedPayloadKg: number
  actuator: ActuatorType
  sensor: SensorSettings
  taskKind: TaskKind
  reference: ReferenceSettings
  taskSettings: TaskSettings
}

export interface SceneObject {
  id: string
  type: SceneObjectType
  posM: number[]
  yawRad: number
  pitchRad: number
  sizeM: number[]
  carried: boolean
  stateText: string
  pointsM: number[][] | null
}

export interface CollisionWarning {
  text: string
  posM: number[]
}

export interface Frame {
  tS: number
  qRad: number[]
  qDotRad: number[]
  qRefRad: number[] | null
  errorRad: number[] | null
  maxErrorRad: number | null
  tauNm: number[]
  toolPosM: number[]
  jointPosM: number[][]
  payloadKg: number
  estimatedPayloadKg: number | null
  gainScale: number | null
  taskPhase: string
  gripperOpening: number
  penDown: boolean
  sceneObjects: SceneObject[]
  collision: CollisionWarning | null
  statusText: string
  /** sahnenin durumu sözle (WinForms'taki nesne kutusu), ör. "kolide 3/4 kavanoz"; nesne yoksa "blok yok" */
  sceneText: string
}

export interface RunResult {
  frames: Frame[]
  stopReason: string | null
}
