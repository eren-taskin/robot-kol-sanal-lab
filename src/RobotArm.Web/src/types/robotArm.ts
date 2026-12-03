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

/** 0: eklem basamağı, 1: beşinci derece, 2: Kartezyen hedef */
export type ReferenceType = 0 | 1 | 2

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
  type: ReferenceType
  targetQRad: number[]
  targetPosM: number[]
  pitchRad: number
  elbowUp: boolean
  startTimeS: number
  motionDurationS: number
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
  reference: ReferenceSettings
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
  statusText: string
}

export interface RunResult {
  frames: Frame[]
  stopReason: string | null
}
