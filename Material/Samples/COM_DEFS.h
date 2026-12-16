/*******************************************************************************
*                            DANIELI AUTOMATION                                *
*------------------------------------------------------------------------------*
*                                                                              *
* FILE:                                                                        *
* COM_DEFS.h                                                                   *
*                                                                              *
*                                                                              *
* OPERATING SYSTEM:                                                            *
* - Windows 2016, 2019, 2022, W10, W11                                         *
*                                                                              *
* MODIFICATION HISTORY:                                                        *
* Date        | Name              | Description                                *
* ------------+-------------------+------------------------------------------- *
*             |                   |                                            *
*******************************************************************************/

#ifndef __COM_DEFS
#define __COM_DEFS 1

typedef unsigned short int WORD;

// Events L2->L1
// -----------------------------------------------------------------------------
#define L2L1_WATCH_DOG                  1500
#define L2L1_DATE_TIME                  1505
#define L2L1_PLANT_DATA                 1510 // NOT USED
#define L2L1_ROLL_DATA                  1520
#define L2L1_PRODUCTION_LIST            1530
#define L2L1_PRODUCTION_LIST_DIM        10   // Production list dimension to L1
#define L2L1_IDENTIF_DATA               1540
#define L2L1_SETUP_DATA                 1550
#define L2L1_PRODUCTION_DATA            1560
#define L2L1_ALLOY_DATA                 1570

// Events L1->L2
// -----------------------------------------------------------------------------
//#define L1L2_STRETCH_DONE               1100 // DISMISSED
#define L1L2_STRETCH_DONE1              1101
#define L1L2_STRETCH_DONE2              1102
#define L1L2_STRETCH_DONE3              1103
#define L1L2_STRETCH_DONE4              1104
#define L1L2_STRETCH_DONE5              1105
#define L1L2_STRETCH_DONE_DIM           2
//#define L1L2_STRETCH_CURVE              1110 // DISMISSED - same code now used for stoppage
#define L1L2_STRETCH_CURVE1             1111
#define L1L2_STRETCH_CURVE2             1112
#define L1L2_STRETCH_CURVE3             1113
#define L1L2_STRETCH_CURVE4             1114
#define L1L2_STRETCH_CURVE5             1115
#define L1L2_STRETCH_CURVE_DIM          2
#define L1L2_ROLL_DATA_REQUEST          1120
#define L1L2_ROLL_DATA_REQUEST_DIM      3
#define L1L2_ROLL_CHANGE_REPORT         1130
#define L1L2_ROLL_CHANGE_REPORT_DIM     3
#define L1L2_IDENTIF_MSG                1140
#define L1L2_IDENTIF_MSG_DIM            5
#define L1L2_COIL_REJECT                1145
#define L1L2_COIL_REJECT_DIM            5
#define L1L2_SETUP_REQ                  1150
#define L1L2_SETUP_REQ_DIM              5
#define L1L2_BEGIN_OF_PASS              1160
#define L1L2_BEGIN_OF_PASS_DIM          5
#define L1L2_END_SPEED_UP               1170
#define L1L2_END_SPEED_UP_DIM           5
#define L1L2_BEGIN_SLOW_DOWN            1190
#define L1L2_BEGIN_SLOW_DOWN_DIM        5
#define L1L2_END_OF_PASS                1200
#define L1L2_END_OF_PASS_DIM            5
#define L1L2_COIL_DIVIDED               1180
#define L1L2_COIL_DIVIDED_DIM           5
#define L1L2_PASS_SCHED_RECALC_REQ      1210
#define L1L2_PASS_SCHED_RECALC_REQ_DIM  5
#define L1L2_PRODUCTION_EVENT           1215
#define L1L2_PRODUCTION_EVENT_DIM       5
#define L1L2_WEIGHT_EVENT               1220
#define L1L2_WEIGHT_EVENT_DIM           5
#define L1L2_STOPPAGE                   1110
#define L1L2_STOPPAGE_DIM               5
#define L1L2_DYNDATA                    1230
#define L1L2_DYNDATA_DIM                5 //DS20130214 reduced from 10 to 5
#define L1L2_THERMALDATA                1240
#define L1L2_THERMALDATA_DIM            5 //DS20130214 reduced from 10 to 5
#define L1L2_IN_SADDLES_TRK             1250
#define L1L2_IN_SADDLES_TRK_DIM         1
#define L1L2_OUT_SADDLES_TRK            1260
#define L1L2_OUT_SADDLES_TRK_DIM        1

#define L1L2_CROSS_PROFILE              1310 // Yield Boost specific
#define L1L2_CROSS_PROFILE_DIM          2

//#define L1L2_DYNDATA_S                  1231
//#define L1L2_DYNDATA_S_DIM              5

// Constants
// -----------------------------------------------------------------------------
#define NUM_STANDS                      2               // Number of stands
#define MAX_NUM_ROLLS                   6               // Max number of rolls per stand
#define MAX_NUM_PASSES                  5               // Max number of passes
#define MAX_NUM_STRETCH                 100             // Max number of stretch
#define MAX_NUM_SADDLES                 20              // Max number of input/output saddles
#define MAX_NUM_LAYERS                  1               // Max number of layers

#define MAX_NUM_STEPS                   (NUM_STANDS * MAX_NUM_PASSES)

#define COIL_ID_SZ                      20              // Coil ID size
#define COMB_ID_SZ                      20              // Combination ID size
#define JOB_ID_SZ                       20              // Job ID size
#define ROLL_ID_SZ                      20              // Roll ID size
#define PAIR_ID_SZ                      10              // Roll Pair ID size
#define MATERIAL_GRADE_SZ               20              // Material grade size
#define ALLOY_CODE_SZ                   20              // Alloy code/description size
#define SETUP_RET_MSG_SZ_L1             48              // Setup return message size to L1
#define STOPPAGE_REASON_SZ_L1           80              // Stoppage reason size to L1

#define	NUM_INT_SHAPE                   25              // Number of Internal Shape Meter Zones
#define NUM_EXT_SHAPE                   0               // Number of External Shape Meter Zones
#define	INT_ZONES_WIDTH                 52              // Width of Internal Zones - [mm]
#define	EXT_ZONES_WIDTH                 0               // Width of External Zones - [mm]

#define NUM_USED_SHAPE                  (NUM_INT_SHAPE )//+ 2*NUM_EXT_SHAPE) //SB20210831 corrected according to landf

//#define RTC_NUM_NOZZLES               12              // Number of on/off independent nozzles for selective cooling (0-36: sel; 27-36: basic; starting from O.S.) - NOT USED
//#define RTC_NUM_BASIC                 3               // Number of basic cooling zones (i.e. central, first external, second external) - NOT USED
#define RTC_NUM_BASIC_NOZZLES           13              // Number of basic cooling independent nozzles (from DS to OS)
#define RTC_NUM_SELECT_NOZZLES          12              // Number of selective cooling independent nozzles (from DS to OS)

#define PROD_LIST_DIM                   10              // Production list dimension to L1

#define MAX_NUM_WELDS                   5               // Weld list dimension to L1
#define MAX_NUM_TARGET_COILS            5               // Cut schedule list dimension to L1

#define MAX_NUM_MEAS					7               // Max number of crown/wedge measures
#define MAX_NUM_PROFILE_VALUES			128             // Max number of cross profile values

#define	NUM_HEADS                       3               // Number of Profile Gauge Heads 

// Mill Status Bits
// -----------------------------------------------------------------------------
#define NUM_MILL_STATUS                 10

#define Off                             1               // 00 = Off (not rolling)
#define	Threading                       2               // 01 = Threading
#define NormalRun                       4               // 02 = Normal Run
#define Hold                            8               // 03 = Hold
#define TailOut                         16              // 04 = Tail Out
#define NormalStop                      32              // 05 = Normal stop
#define AutomaticFastStop               64              // 06 = Automatic fast stop
#define FastStopOper                    128             // 07 = Fast stop by operator
#define EmergencyStop                   256             // 08 = Emergency stop
#define Acceleration                    512             // 09 = Acceleration/Deceleration

#define RollingStatus (Threading | NormalRun | Hold | TailOut | NormalStop | AutomaticFastStop | FastStopOper | EmergencyStop | Acceleration )
#define MillStop (NormalStop | AutomaticFastStop | FastStopOper | EmergencyStop)
#define MillRun (Threading | NormalRun | Hold | TailOut | Acceleration)

// Stand Status Bits
// -----------------------------------------------------------------------------
#define NUM_STAND_STATUS                11

#define Undefined                       1               // 00 = undefined (e.g. rolling)
#define	Stand1Calibration               2               // 01 = stand #1 in calibration
#define Stand1RollChange                4               // 02 = stand #1 in roll change
#define	Stand2Calibration               8               // 03 = stand #2 in calibration
#define Stand2RollChange                16              // 04 = stand #2 in roll change
#define	Stand3Calibration               32              // 05 = stand #3 in calibration
#define Stand3RollChange                64              // 06 = stand #3 in roll change
#define	Stand4Calibration               128             // 07 = stand #4 in calibration
#define Stand4RollChange                256             // 08 = stand #4 in roll change
#define	Stand5Calibration               512             // 09 = stand #5 in calibration
#define Stand5RollChange                1024            // 10 = stand #5 in roll change

#define MillRollChange (Stand1RollChange | Stand2RollChange | Stand3RollChange | Stand4RollChange | Stand5RollChange)
#define MillCalibration (Stand1Calibration | Stand2Calibration | Stand3Calibration | Stand4Calibration | Stand5Calibration)

// Device Status Bits
// -----------------------------------------------------------------------------
#define NUM_DEVICE_STATUS               8

#define XRayBeforeStand1                1               // 00 = x-ray before stand #1
#define LaserBeforeStand1               2               // 01 = speed meas. before stand #1
#define	XRayAfterStand1                 4               // 02 = x-ray after stand #1 (before stand #2)       - NOT USED
#define LaserAfterStand1                8               // 03 = speed meas. after stand #1 (before stand #2) - NOT USED
#define XRayAfterStand2                 16              // 04 = x-ray after stand #2 (before stand #3)       - NOT USED
#define LaserAfterStand2                32              // 05 = speed meas. after stand #2 (before stand #3) - NOT USED
#define XRayAfterStand3                 64              // 06 = x-ray after stand #3 (before stand #4)       - NOT USED
#define LaserAfterStand3                128             // 07 = speed meas. after stand #3 (before stand #4) - NOT USED
#define XRayAfterStand4                 256             // 08 = x-ray after stand #4 (before stand #5)       - NOT USED
#define LaserAfterStand4                512             // 09 = speed meas. after stand #4 (before stand #5) - NOT USED
#define XRayAfterStand5                 1024            // 10 = x-ray after stand #5                         - NOT USED
#define LaserAfterStand5                2048            // 11 = speed meas. after stand #5                   - NOT USED
#define ShapemeterBeforeFirstStand      4096            // 12 = shapemeter before the first stand
#define ShapemeterAfterLastStand        8192            // 13 = shapemeter after the last stand
#define EntryStripTemp                  16384           // 14 = entry pyrometer
#define ExitStripTemp                   32768           // 15 = exit pyrometer
#define ProfileGauge                    65536           // 16 = profile gauge


// Use Measures Bits
// -----------------------------------------------------------------------------
#define NUM_MEASURES_BITS               3

#define UseMeasuredWidth                1
#define UseMeasuredDiameter             2
#define UseMeasuredWeight               4

// Constants
// -----------------------------------------------------------------------------
// Structure L1L2_OnlineSetupReq_T
// NOT USED
#define CCoilReject                     0               // Coil reject message type
#define CSetupRequest                   1               // Setup request message type

// L1L2_DynamicData_T                                   // NOT USED
// L1L2_ThermalData_T                                   // NOT USED
#define CL2Disabled                     0               // Level 2 disabled
#define CL2Enabled                      1               // Level 2 ensabled

// L2L1_CoilSetup_T, PassStp_T
#define AGC_MODE_UNDEFINED              0               // AGC Control Mode Default/Undefined
#define AGC_MODE_POSITION               1               // AGC Control Mode Position
#define AGC_MODE_TENSION                2               // AGC Control Mode Tension
#define AGC_MODE_RECOILING              3               // AGC Control Mode Recoiling
#define AGC_MODE_FORCE                  4               // AGC Control Mode Force      (Temper/Skinpass only) - NOT USED
#define AGC_MODE_ELONGATION             5               // AGC Control Mode Elongation (Temper/Skinpass only) - NOT USED

#define TEMPER_MODE_UNDEFINED           0               // Temper Mode Default/Undefined
#define TEMPER_MODE_DRY                 1               // Temper Mode Dry
#define TEMPER_MODE_WET                 2               // Temper Mode Wet

// Statuses
#define L2_ACTIVE                       1
#define L2_NOTACTIVE                    0

// Structure L1L2_OnlineSetupReq_T
#define USE_MEASURE_WIDTH_BIT           1
#define USE_MEASURE_DIAM_BIT            2
#define USE_MEASURE_WEIGHT_BIT          3

// Structure L1L2_IdentifMessage_T
#define IDENTIF_CODE_ERROR             -1
#define IDENTIF_CODE_REQUEST            0
#define IDENTIF_CODE_CONFIRM            1

// Coil cut mode message codes (from/to L1)
// Structure L2L1_SetupData_T
#define CUT_MODE_NONE   0	// no cut
#define CUT_MODE_LEN    1	// target cut by length
#define CUT_MODE_WGT    2	// target cut by weight
//#define CUT_MODE_DMT  3	// target cut by diameter
#define CUT_MODE_PWLD   3	// target cut at weld coming from previous line

// Types
// -----------------------------------------------------------------------------
typedef char T_coil_id[COIL_ID_SZ];
typedef char T_prod_order[COIL_ID_SZ];
typedef char T_op_step[COIL_ID_SZ];
typedef char T_comb_id[COMB_ID_SZ];
typedef char T_job_id[JOB_ID_SZ];
typedef char T_roll_id[ROLL_ID_SZ];
typedef char T_pair_id[PAIR_ID_SZ];
typedef char T_mat_id[MATERIAL_GRADE_SZ];
typedef char T_alloy_id[ALLOY_CODE_SZ];
typedef char T_dttm_st[20];	// datetime string

// L2L1 Data Structures
// -----------------------------------------------------------------------------
struct DateTime_T
{
    int date_time_number;
    char date_time_string[20];
};

struct RollData_T
{
    T_roll_id roll_id[MAX_NUM_ROLLS];                   // Roll(s) ID (order: from upper to lower roll)
//  T_pair_id pair_id[MAX_NUM_ROLLS];                   // Pair ID
    float diameter[MAX_NUM_ROLLS];                      // Diameter(s) (order: from upper to lower roll) - [mm]
    int stand_no;                                       // Physical Stand Number
    int stand_type;                                     // Stand Type (0= disabled; 1= 4-High; 2= 6Hi or Z-High; 3= 8-Hi; 4= 20-Hi)
    float DS_taper_length[MAX_NUM_ROLLS];               // DS  Taper Length - [mm]
    float NDS_taper_length[MAX_NUM_ROLLS];              // NDS Taper Length - [mm]
    float spare2[6];
    float spare3[6];
};

struct IdentifData_T
{
    int IN_COIL_NO;                                     // Input Coil L2 identifier
    T_coil_id IN_COIL_ID;                               // Input Coil L1 identifier
    T_mat_id MATERIAL_GRADE_ID;                         // Material Grade identifier

    float WIDTH;                                        // Coil entry width [mm]
    float THICKNESS;                                    // Coil entry thickness [mm]
    float LENGTH;                                       // Coil length [m]
    float WEIGHT;                                       // Coil weight [kg]
    float EXT_DIAMETER;                                 // External diameter [mm]
    float INT_DIAMETER;                                 // Internal diameter [mm]
    float TARGET_THICKNESS;                             // Target thickness [mm]
    int TARGET_PAPER;                                   // Target Paper              // NOT USED
    int SOURCE_CODE;                                    // Input Coil source code
    int POSITION_CODE;                                  // Input Coil position code
    int WORKING_MODE;                                   // Working Mode
    int AGC_CON_MODE;                                   // AGC Control Mode          // NOT USED
    float SPARE1;
    float SPARE2;
};

struct WeldData_T
{
    int WELD_TYPE;                      // Weld type code
    int WELD_MARK;                      // Weld mark flag
    float WELD_POS;                     // Weld position - from coil head [m]
    float SPARE;                        // Spare - NOT USED
};

struct TargetCoil_T
{
    int CUT_MODE;                       // coil cut mode: 0= at weld; 1= by length; 2 = by weight; 3= by diameter
    float PRESET_CUT;                   // coil cut target (see cut mode: 0= [kg]; 1= [m]; 2= [kg]; 3= [mm])
    int WELD_ALLOWED_FLAG;              // weld allowed flag: 0= no; 1= yes
    float LENGTH;                       // target coil length [m]
    float WEIGHT;                       // target coil weight [kg]
    float EXT_DIAMETER;                 // target coil diameter [mm]  - NOT USED
    float SPARE[3];                     // spare - NOT USED
};
//
//struct InterStandStp_T
//{
//    float THD_SP_TEN;                                   // Threading speed interstand tension reference - [MPa]
//    float LOW_SP_TEN;                                   // Low speed interstand tension reference - [MPa]
//    float FULL_SP_TEN;                                  // Full speed interstand tension reference - [MPa]
//
//    float SPARE[10];                                    // Spare
//};
//
//struct StandStp_T
//{
//    // Setup for rolling
////  int HGC_MODE;                         // BOHLER     // HGC Mode (0 = Big Cylinder; 1= Small Cylinder)
//    int AGC_CON_MODE;                                   // AGC Control Mode (1 = Position Control (2 = Tension control – NOT USED) 3 = Rewinding pass only)
//    int TEMPER_MODE;                                    // Temper Mode - NOT USED
//
//    float STD_EN_THK;                                   // Entry Thickness in low and full speed - [mm]
//    float STD_THD_EN_THK;                               // Entry Thickness in threading          - [mm]
//    float STD_EX_THK;                                   // Exit  Thickness in low and full speed - [mm]
//    float STD_THD_EX_THK;                               // Exit  Thickness in threading          - [mm]
//
//    float EN_TEN;                                       // Entry Tension in full-speed - [MPa]
//    float LOW_EN_TEN;                                   // Entry Tension in low-speed  - [MPa]
//    float THD_EN_TEN;                                   // Entry Tension in threading  - [MPa]
//    float EX_TEN;                                       // Exit  Tension in full-speed - [MPa]
//    float LOW_EX_TEN;                                   // Exit  Tension in low-speed  - [MPa]
//    float THD_EX_TEN;                                   // Exit  Tension in threading  - [MPa]
//
//    float FULL_MILL_SPEED;                              // Mill full      speed - [mpm]
//    float LOW_MILL_SPEED;                               // Mill low       speed - [mpm]
//    float THD_MILL_SPEED;                               // Mill threading speed - [mpm]
//
//    float THD_SP_FORCE;                                 // Threading speed Rolling force - [kN]
//    float LOW_SP_FORCE;                                 // Low       speed Rolling force - [kN]
//    float FULL_SP_FORCE;                                // Full      speed Rolling force - [kN]
//    float FULL_SP_ELONGATION;                           // Elongation at full speed - [%]  - NOT USED
//
//    float MAX_FORCE;                                    // Max Rolling force - [kN]
//    float MIN_FORCE;                                    // Min Rolling force - [kN]
//    float TAIL_OUT_FORCE_REDUCTION;                     // Force percentage used during tail out to be subtracted from FULL_SP_FORCE - [%] - NOT USED
//
//    // Flatness setup - Work Roll Bending/Shifting
//    float THD_SP_WR_BEND;                               // Threading speed Work roll bending - [kN]
//    float THD_SP_DWR_BEND;                              // Threading speed Differential Work roll bending DS-NDS - [kN] - NOT USED
//    float LOW_SP_WR_BEND;                               // Low       speed Work roll bending - [kN]
//    float LOW_SP_DWR_BEND;                              // Low       speed Differential Work roll bending DS-NDS - [kN] - NOT USED
//    float FULL_SP_WR_BEND;                              // Full      speed Work roll bending - [kN]
//    float FULL_SP_DWR_BEND;                             // Full      speed Differential Work roll bending DS-NDS - [kN] - NOT USED
//    float THD_SP_WR_BEND_SLOPE;                         // Threading speed Gain WR Bending / Rolling Force - [-]
//    float LOW_SP_WR_BEND_SLOPE;                         // Low       speed Gain WR Bending / Rolling Force - [-]
//    float FULL_SP_WR_BEND_SLOPE;                        // Full      speed Gain WR Bending / Rolling Force - [-]
//    float THD_SP_WR_SHIFT;                              // Threading speed Work roll shifting - [mm]                    - NOT USED
//    float LOW_SP_WR_SHIFT;                              // Low       speed Work roll shifting - [mm]                    - NOT USED
//    float FULL_SP_WR_SHIFT;                             // Full      speed Work roll shifting - [mm]                    - NOT USED
//
//    // Flatness setup - Intermediate Roll Bending/Shifting
//    float THD_SP_IR_BEND;                               // Threading speed Intermediate roll bending - [kN]                     - NOT USED
//    float THD_SP_DIR_BEND;                              // Threading speed Differential intermediate roll bending DS-NDS - [kN] - NOT USED
//    float LOW_SP_IR_BEND;                               // Low       speed Intermediate roll bending - [kN]                     - NOT USED
//    float LOW_SP_DIR_BEND;                              // Low       speed Differential intermediate roll bending DS-NDS - [kN] - NOT USED
//    float FULL_SP_IR_BEND;                              // Full      speed Intermediate roll bending - [kN]                     - NOT USED
//    float FULL_SP_DIR_BEND;                             // Full      speed Differential intermediate roll bending DS-NDS - [kN] - NOT USED
//    float THD_SP_IR_BEND_SLOPE;                         // Threading speed Gain IR Bending / Rolling Force - [-]                - NOT USED
//    float LOW_SP_IR_BEND_SLOPE;                         // Low       speed Gain IR Bending / Rolling Force - [-]                - NOT USED
//    float FULL_SP_IR_BEND_SLOPE;                        // Full      speed Gain IR Bending / Rolling Force - [-]                - NOT USED
//    float THD_SP_IR_SHIFT;                              // Threading speed Intermediate roll shifting - [mm]                    - NOT USED
//    float LOW_SP_IR_SHIFT;                              // Low       speed Intermediate roll shifting - [mm]                    - NOT USED
//    float FULL_SP_IR_SHIFT;                             // Full      speed Intermediate roll shifting - [mm]                    - NOT USED
//
//    float THD_SP_TILTING;                               // Threading speed tilting: DS-NDS - [mm]
//
//    float THD_SP_FSLIP;                                 // Threading speed forward slip [0,1]
//    float LOW_SP_FSLIP;                                 // Low       speed forward slip [0,1]
//    float FULL_SP_FSLIP;                                // Full      speed forward slip [0,1]
//
//    float TILTING_SHAPE;                                // Tilting Shape - NEW
//    float TRG_SHAPE_BOW;                                // Target shape bow - [I-Units]
//    float TRG_SHAPE_QB;                                 // Target shape quarter buckle – [I-Units]
//
//    float EN_TEN_TO_EN_THK;                             // Sensitivity gain entry tension / entry thickness - [MPa/mm]             - NOT USED
//    float KM_EN_THK;                                    // Sensitivity gain full speed rolling force/entry thickness - [kN/mm]
//    float KM_EX_THK;                                    // Sensitivity gain full speed rolling force/exit thickness - [kN/mm]
//    float KM_EN_TEN;                                    // Sensitivity gain full speed rolling force/entry tension - [kN/MPa]
//    float KM_EX_TEN;                                    // Sensitivity gain full speed rolling force/exit tension - [kN/MPa]
//    float KM_EX_SPD;                                    // Sensitivity gain full speed rolling force/exit speed - [kN/mpm]
//    float KM_ELONG;                                     // Sensitivity gain full speed rolling force/elongation - [kN/%]           - NOT USED
//
//    float EN_TEN_TO_EN_THK_LOW;                         // Sensitivity gain low speed entry tension / entry thickness - [MPa/mm]   - NOT USED
//    float KM_EN_THK_LOW;                                // Sensitivity gain low  speed rolling force/entry thickness - [kN/mm]     - NOT USED
//    float KM_EX_THK_LOW;                                // Sensitivity gain low  speed rolling force/exit thickness - [kN/mm]
//    float KM_EN_TEN_LOW;                                // Sensitivity gain low  speed rolling force/entry tension - [kN/MPa]
//    float KM_EX_TEN_LOW;                                // Sensitivity gain low  speed rolling force/exit tension - [kN/MPa]
//    float KM_EX_SPD_LOW;                                // Sensitivity gain low  speed rolling force/exit speed - [kN/mpm]
//    float KM_ELONG_LOW;                                 // Sensitivity gain low  speed rolling force/elongation - [kN/%]           - NOT USED
//
//    int STRETCH_EST_ENABLED;                            // Enabled stretch estimation flag. 0 = Disabled 1 = Enabled
//    float STRETCH_THD_SP;                               // Threading speed stretch - [mm]
//    float STRETCH_LOW_SP;                               // Low       speed stretch - [mm]
//    float STRETCH_FULL_SP;                              // Full      speed stretch - [mm]
//    float AVG_YS;                                       // Average Yield Stress - [MPa]
//    float MU_EST;                                       // Estimated Friction Coefficient - [-]
//
//    float FORCE_SENSPOLY[5];                            // Force   sensitivity coefficients - [-]
//    float TILT_SENSPOLY[5];                             // Tilting sensitivity coefficients - [-]
//    float WRB_SENSPOLY[5];                              // WRB     sensitivity coefficients - [-]
//    float IRB_SENSPOLY[5];                              // IRB     sensitivity coefficients - [-] - NOT USED
//    float WRS_SENSPOLY[5];                              // WRS     sensitivity coefficients - [-] - NOT USED
//    float IRS_SENSPOLY[5];                              // IRS     sensitivity coefficients - [-] - NOT USED
//
//    int EN_COIL_COOL_STATUS[3];                         // Entry Strip Cooling ON/OFF (1:central zone, 2:first external zone, 3:second external zone) - [-] - NOT USED
//    int EX_COIL_COOL_STATUS[3];                         // Exit  Strip Cooling ON/OFF (1:central zone, 2:first external zone, 3:second external zone) - [-] - NOT USED
//
//    int EN_BASIC_COOL_STATUS[1];                        // Entry Work Roll Basic Cooling ON/OFF (1:central zone, 2:first external zone, 3:second external zone) - [-] - TO CHECK
//    int EX_BASIC_COOL_STATUS[1];                        // Exit  Work Roll Basic Cooling ON/OFF (1:central zone, 2:first external zone, 3:second external zone) - [-] - TO CHECK
//
//    int EN_SEL_COOL_STATUS;                             // Entry Work Roll Selective Cooling ON/OFF - [-] - TO CHECK
//    int EX_SEL_COOL_STATUS;                             // Exit  Work Roll Selective Cooling ON/OFF - [-] - TO CHECK
//
//	//float THD_SP_WEDGE_TILTING;                       // Threading speed - Tilting by wedge                      - [mm]
//	//float THD_SP_TRG_SHAPE_BOW;                       // Threading speed - Target shape bow                      - [I-Units]
//	//float THD_SP_BOW_TO_WRB_GAIN;                     // Threading speed - (WRB / Target shape bow) Gain         - [kN/I-Units]
//	//float THD_SP_CRW_TO_BOW_GAIN;                     // Threading speed - (Target shape bow / Strip Crown) Gain - [I-Units/µm]
//
//    float SPARE[6];                                     // Spare
//};

struct InterStandStp_T
{
    float THD_SP_TEN;                                   // Threading speed interstand tension reference - [MPa]
    float LOW_SP_TEN;                                   // Low speed interstand tension reference - [MPa]
    float FULL_SP_TEN;                                  // Full speed interstand tension reference - [MPa]

    float SPARE[10];                                    // Spare
};

struct StandStp_T
{
    // Setup for rolling
//  int HGC_MODE;                         // BOHLER     // HGC Mode (0 = Big Cylinder; 1= Small Cylinder)
    int AGC_CON_MODE;                                   // AGC Control Mode (1 = Position Control (2 = Tension control – NOT USED) 3 = Rewinding pass only)
    int TEMPER_MODE;                                    // Temper Mode - NOT USED

    float STD_EN_THK;                                   // Entry Thickness in low and full speed - [mm]
    float STD_THD_EN_THK;                               // Entry Thickness in threading          - [mm]
    float STD_EX_THK;                                   // Exit  Thickness in low and full speed - [mm]
    float STD_THD_EX_THK;                               // Exit  Thickness in threading          - [mm]

    float EN_TEN;                                       // Entry Tension in full-speed - [MPa]
    float LOW_EN_TEN;                                   // Entry Tension in low-speed  - [MPa]
    float THD_EN_TEN;                                   // Entry Tension in threading  - [MPa]
    float EX_TEN;                                       // Exit  Tension in full-speed - [MPa]
    float LOW_EX_TEN;                                   // Exit  Tension in low-speed  - [MPa]
    float THD_EX_TEN;                                   // Exit  Tension in threading  - [MPa]

    float FULL_MILL_SPEED;                              // Mill full      speed - [mpm]
    float LOW_MILL_SPEED;                               // Mill low       speed - [mpm]
    float THD_MILL_SPEED;                               // Mill threading speed - [mpm]

    float THD_SP_FORCE;                                 // Threading speed Rolling force - [kN]
    float LOW_SP_FORCE;                                 // Low       speed Rolling force - [kN]
    float FULL_SP_FORCE;                                // Full      speed Rolling force - [kN]
    float FULL_SP_ELONGATION;                           // Elongation at full speed - [%]  - NOT USED

    float MAX_FORCE;                                    // Max Rolling force - [kN]
    float MIN_FORCE;                                    // Min Rolling force - [kN]
    float TAIL_OUT_FORCE_REDUCTION;                     // Force percentage used during tail out to be subtracted from FULL_SP_FORCE - [%] - NOT USED

    // Flatness setup - Work Roll Bending/Shifting
    float THD_SP_WR_BEND;                               // Threading speed Work roll bending - [kN]
    float THD_SP_DWR_BEND;                              // Threading speed Differential Work roll bending DS-NDS - [kN] - NOT USED
    float LOW_SP_WR_BEND;                               // Low       speed Work roll bending - [kN]
    float LOW_SP_DWR_BEND;                              // Low       speed Differential Work roll bending DS-NDS - [kN] - NOT USED
    float FULL_SP_WR_BEND;                              // Full      speed Work roll bending - [kN]
    float FULL_SP_DWR_BEND;                             // Full      speed Differential Work roll bending DS-NDS - [kN] - NOT USED
    float THD_SP_WR_BEND_SLOPE;                         // Threading speed Gain WR Bending / Rolling Force - [-]
    float LOW_SP_WR_BEND_SLOPE;                         // Low       speed Gain WR Bending / Rolling Force - [-]
    float FULL_SP_WR_BEND_SLOPE;                        // Full      speed Gain WR Bending / Rolling Force - [-]
    float THD_SP_WR_SHIFT;                              // Threading speed Work roll shifting - [mm]                    - NOT USED
    float LOW_SP_WR_SHIFT;                              // Low       speed Work roll shifting - [mm]                    - NOT USED
    float FULL_SP_WR_SHIFT;                             // Full      speed Work roll shifting - [mm]                    - NOT USED

    // Flatness setup - Intermediate Roll Bending/Shifting
    float THD_SP_IR_BEND;                               // Threading speed Intermediate roll bending - [kN]                     - NOT USED
    float THD_SP_DIR_BEND;                              // Threading speed Differential intermediate roll bending DS-NDS - [kN] - NOT USED
    float LOW_SP_IR_BEND;                               // Low       speed Intermediate roll bending - [kN]                     - NOT USED
    float LOW_SP_DIR_BEND;                              // Low       speed Differential intermediate roll bending DS-NDS - [kN] - NOT USED
    float FULL_SP_IR_BEND;                              // Full      speed Intermediate roll bending - [kN]                     - NOT USED
    float FULL_SP_DIR_BEND;                             // Full      speed Differential intermediate roll bending DS-NDS - [kN] - NOT USED
    float THD_SP_IR_BEND_SLOPE;                         // Threading speed Gain IR Bending / Rolling Force - [-]                - NOT USED
    float LOW_SP_IR_BEND_SLOPE;                         // Low       speed Gain IR Bending / Rolling Force - [-]                - NOT USED
    float FULL_SP_IR_BEND_SLOPE;                        // Full      speed Gain IR Bending / Rolling Force - [-]                - NOT USED
    float THD_SP_IR_SHIFT;                              // Threading speed Intermediate roll shifting - [mm]                    - NOT USED
    float LOW_SP_IR_SHIFT;                              // Low       speed Intermediate roll shifting - [mm]                    - NOT USED
    float FULL_SP_IR_SHIFT;                             // Full      speed Intermediate roll shifting - [mm]                    - NOT USED

    float THD_SP_TILTING;                               // Threading speed tilting: DS-NDS - [mm]

    float THD_SP_FSLIP;                                 // Threading speed forward slip [0,1]
    float LOW_SP_FSLIP;                                 // Low       speed forward slip [0,1]
    float FULL_SP_FSLIP;                                // Full      speed forward slip [0,1]

    float TILTING_SHAPE;                                // Tilting Shape - NEW
    float TRG_SHAPE_BOW;                                // Target shape bow - [I-Units]
    float TRG_SHAPE_QB;                                 // Target shape quarter buckle – [I-Units]

    float EN_TEN_TO_EN_THK;                             // Sensitivity gain entry tension / entry thickness - [MPa/mm]             - NOT USED
    float KM_EN_THK;                                    // Sensitivity gain full speed rolling force/entry thickness - [kN/mm]
    float KM_EX_THK;                                    // Sensitivity gain full speed rolling force/exit thickness - [kN/mm]
    float KM_EN_TEN;                                    // Sensitivity gain full speed rolling force/entry tension - [kN/MPa]
    float KM_EX_TEN;                                    // Sensitivity gain full speed rolling force/exit tension - [kN/MPa]
    float KM_EX_SPD;                                    // Sensitivity gain full speed rolling force/exit speed - [kN/mpm]
    float KM_ELONG;                                     // Sensitivity gain full speed rolling force/elongation - [kN/%]           - NOT USED

    float EN_TEN_TO_EN_THK_LOW;                         // Sensitivity gain low speed entry tension / entry thickness - [MPa/mm]   - NOT USED
    float KM_EN_THK_LOW;                                // Sensitivity gain low  speed rolling force/entry thickness - [kN/mm]     - NOT USED
    float KM_EX_THK_LOW;                                // Sensitivity gain low  speed rolling force/exit thickness - [kN/mm]
    float KM_EN_TEN_LOW;                                // Sensitivity gain low  speed rolling force/entry tension - [kN/MPa]
    float KM_EX_TEN_LOW;                                // Sensitivity gain low  speed rolling force/exit tension - [kN/MPa]
    float KM_EX_SPD_LOW;                                // Sensitivity gain low  speed rolling force/exit speed - [kN/mpm]
    float KM_ELONG_LOW;                                 // Sensitivity gain low  speed rolling force/elongation - [kN/%]           - NOT USED

    int STRETCH_EST_ENABLED;                            // Enabled stretch estimation flag. 0 = Disabled 1 = Enabled
    float STRETCH_THD_SP;                               // Threading speed stretch - [mm]
    float STRETCH_LOW_SP;                               // Low       speed stretch - [mm]
    float STRETCH_FULL_SP;                              // Full      speed stretch - [mm]
    float AVG_YS;                                       // Average Yield Stress - [MPa]
    float MU_EST;                                       // Estimated Friction Coefficient - [-]

    float FORCE_SENSPOLY[5];                            // Force   sensitivity coefficients - [-]
    float TILT_SENSPOLY[5];                             // Tilting sensitivity coefficients - [-]
    float WRB_SENSPOLY[5];                              // WRB     sensitivity coefficients - [-]
    float IRB_SENSPOLY[5];                              // IRB     sensitivity coefficients - [-] - NOT USED
    float WRS_SENSPOLY[5];                              // WRS     sensitivity coefficients - [-] - NOT USED
    float IRS_SENSPOLY[5];                              // IRS     sensitivity coefficients - [-] - NOT USED

    int EN_COIL_COOL_STATUS[3];                         // Entry Strip Cooling ON/OFF (1:central zone, 2:first external zone, 3:second external zone) - [-] - NOT USED
    int EX_COIL_COOL_STATUS[3];                         // Exit  Strip Cooling ON/OFF (1:central zone, 2:first external zone, 3:second external zone) - [-] - NOT USED

    int EN_BASIC_COOL_STATUS[1];                        // Entry Work Roll Basic Cooling ON/OFF (1:central zone, 2:first external zone, 3:second external zone) - [-] - TO CHECK
    int EX_BASIC_COOL_STATUS[1];                        // Exit  Work Roll Basic Cooling ON/OFF (1:central zone, 2:first external zone, 3:second external zone) - [-] - TO CHECK

    int EN_SEL_COOL_STATUS;                             // Entry Work Roll Selective Cooling ON/OFF - [-] - TO CHECK
    int EX_SEL_COOL_STATUS;                             // Exit  Work Roll Selective Cooling ON/OFF - [-] - TO CHECK

    //float THD_SP_WEDGE_TILTING;                       // Threading speed - Tilting by wedge                      - [mm]
    //float THD_SP_TRG_SHAPE_BOW;                       // Threading speed - Target shape bow                      - [I-Units]
    //float THD_SP_BOW_TO_WRB_GAIN;                     // Threading speed - (WRB / Target shape bow) Gain         - [kN/I-Units]
    //float THD_SP_CRW_TO_BOW_GAIN;                     // Threading speed - (Target shape bow / Strip Crown) Gain - [I-Units/µm]

    float SPARE[6];                                     // Spare
};

struct FlyingStp_T
{
    float TRG_MILL_SPEED[NUM_STANDS][NUM_STANDS+1];     // Target mill speed [mpm]
    float TRG_INTER_TENS[NUM_STANDS+1][NUM_STANDS+1];   // Target interstand tension [kN]
};
//
//struct PassStp_T
//{
//    float PASS_EN_THK;                                  // Pass Entry Thickness - [mm]
//    float PASS_THD_EN_THK;                              // Pass Threading Entry Thickness - [mm]
//    float PASS_EX_THK;                                  // Pass Exit Thickness - [mm]
//    float PASS_THD_EX_THK;                              // Pass Threading Exit Thickness - [mm]
//
//    float THD_LEN_THRESHOLD1;                           // Length of strip after the first down stream engaged stand - [m] - NOT USED
//    float THD_LEN_THRESHOLD2;                           // Length of strip required to complete transition from threading setup to low-speed setup - [m] - NOT USED
//                                                        // (i.e. start and stop points to perform the transition form threading setup and low-speed setup)
//
//    float EN_TEN;                                       // Entry specific tension reference - for first pass this is applied by POR - [MPa]
//    float EX_TEN;                                       // Exit  specific tension reference - for last  pass this is applied by DTR - [MPa]
//    float EN_YS;                                        // Entry Yield Stress - [MPa]
//    float EX_YS;                                        // Exit  Yield Stress - [MPa]
//    float FULL_EX_SPEED;                                // Strip exit full      speed - [mpm]
//    float LOW_EX_SPEED;                                 // Strip exit low       speed - [mpm]
//    float THD_EX_SPEED;                                 // Strip exit threading speed - [mpm]
//    int OP_MODE_EN;                                     // Gear Stage of Pass Entry Coiler - NOT USED
//    int OP_MODE_EX;                                     // Gear Stage of Pass Exit  Coiler - NOT USED
//
//    int EX_GRIP_BELTWRAP;                               // Gripper / Belt Wrapper Exit Side
//    float TENS_EXPIRE_SPEED;                            // Low speed tension reference expiring speed referred to the exit thickness - [mpm] - NOT USED
//
//    float EN_FLATTENER_INTERMESH;                       // Entry Flattener Intermesh - [mm] 
//    float EX_FLATTENER_INTERMESH;                       // Exit  Flattener Intermesh - [mm] - NOT USED
//    float EN_SHEAR_KNIVES_GAP;                          // Entry Shear Knives Gap    - [mm]
//    float EX_SHEAR_KNIVES_GAP;                          // Exit  Shear Knives Gap    - [mm]
//
//    float BRIDLE_GAP;                                   // Bridle gap - [mm]
//    float ANTICRIMPING_ROLL_POS;            // NEW      // Anticrimping roll position - [mm] - NOT USED
//    float OIL_AMOUNT;                       // NEW      // Oil amount - [g/m2] - NOT USED
//
////  int PROD_TIME;                                      // Production Time - [s]
////  int OPER_TIME;                                      // Operator   Time - [s]
//
//    int EN_WIPERS;                                      // Entry air wipers flag - 0 = OFF; 1 = ON
//    int EX_WIPERS;                                      // Exit  air wipers flag - 0 = OFF; 1 = ON
//    float HOLD_DOWN_FORCE;                              // Hold down force - [%] - NOT USED
//
//    float SPARE[4];                                     // Spare
//
//    struct InterStandStp_T INTERSTAND_STP[NUM_STANDS-1];// Interstand setups
//    struct StandStp_T STAND_STP[NUM_STANDS];            // Stand setups
//};
struct PassStp_T
{
    float PASS_EN_THK;                                  // Pass Entry Thickness - [mm]
    float PASS_THD_EN_THK;                              // Pass Threading Entry Thickness - [mm]
    float PASS_EX_THK;                                  // Pass Exit Thickness - [mm]
    float PASS_THD_EX_THK;                              // Pass Threading Exit Thickness - [mm]

    float THD_LEN_THRESHOLD1;                           // Length of strip after the first down stream engaged stand - [m] - NOT USED
    float THD_LEN_THRESHOLD2;                           // Length of strip required to complete transition from threading setup to low-speed setup - [m] - NOT USED
    // (i.e. start and stop points to perform the transition form threading setup and low-speed setup)

    float EN_TEN;                                       // Entry specific tension reference - for first pass this is applied by POR - [MPa]
    float EX_TEN;                                       // Exit  specific tension reference - for last  pass this is applied by DTR - [MPa]
    float EN_YS;                                        // Entry Yield Stress - [MPa]
    float EX_YS;                                        // Exit  Yield Stress - [MPa]
    float FULL_EX_SPEED;                                // Strip exit full      speed - [mpm]
    float LOW_EX_SPEED;                                 // Strip exit low       speed - [mpm]
    float THD_EX_SPEED;                                 // Strip exit threading speed - [mpm]
    int OP_MODE_EN;                                     // Gear Stage of Pass Entry Coiler - NOT USED
    int OP_MODE_EX;                                     // Gear Stage of Pass Exit  Coiler - NOT USED

    int EX_GRIP_BELTWRAP;                               // Gripper / Belt Wrapper Exit Side
    float TENS_EXPIRE_SPEED;                            // Low speed tension reference expiring speed referred to the exit thickness - [mpm] - NOT USED

    float EN_FLATTENER_INTERMESH_HEAD;                  // Entry Flattener Intermesh - [mm] HEAD
    float EX_FLATTENER_INTERMESH_HEAD;                  // Exit  Flattener Intermesh - [mm] HEAD 
    float EN_FLATTENER_INTERMESH_TAIL;                  // Entry Flattener Intermesh - [mm] TAIL
    float EX_FLATTENER_INTERMESH_TAIL;                  // Exit  Flattener Intermesh - [mm] TAIL
    float EN_SHEAR_KNIVES_GAP;                          // Entry Shear Knives Gap    - [mm]
    float EX_SHEAR_KNIVES_GAP;                          // Exit  Shear Knives Gap    - [mm]

    float BRIDLE_GAP;                                   // Bridle gap - [mm]
    float ANTICRIMPING_ROLL_POS;            // NEW      // Anticrimping roll position - [mm] - NOT USED
    float OIL_AMOUNT;                       // NEW      // Oil amount - [g/m2] - NOT USED

    //  int PROD_TIME;                                      // Production Time - [s]
    //  int OPER_TIME;                                      // Operator   Time - [s]

    int EN_WIPERS;                                      // Entry air wipers flag - 0 = OFF; 1 = ON
    int EX_WIPERS;                                      // Exit  air wipers flag - 0 = OFF; 1 = ON
    float HOLD_DOWN_FORCE;                              // Hold down force - [%] - NOT USED

    float SPARE[4];                                     // Spare

    struct InterStandStp_T INTERSTAND_STP[NUM_STANDS - 1];// Interstand setups
    struct StandStp_T STAND_STP[NUM_STANDS];            // Stand setups
};

struct SetupHeader_T
{
    int IN_COIL_NO;                                     // Input Coil L2 identifier
    T_coil_id IN_COIL_ID;                               // Input Coil L1 identifier

    int RET_CODE;                                       // 1 = Calculation Success; 2 = Recalculation Success; 3 = Calculation Warning; 4 = Recalculation Warning; -1 = Calculation Fail; -2 = Recalculation Fail;
    char RET_MSG[SETUP_RET_MSG_SZ_L1];                  // Return message

    T_mat_id MAT_GRADE_ID;                              // Material Grade Code
    T_alloy_id S_ALLOY_CODE;                            // Alloy code to be used for configuring the x-ray
    int I_ALLOY_CODE;                                   // Alloy code to be used for configuring the x-ray
};


//
//struct CoilSetup_T
//{
//    int DISABLED_STAND;                                 // 1...N bitmask Disabled stand flags. 1 = Disabled 0 = Enabled  - NOT USED
//    int WORKING_MODE;                                   // Working Mode (Rolling/Skinpass/Recoiling)
//    int ROLLING_MODE;                                   // Rolling Mode Code (Bright / Shotblast) - NOT USED
//    int STAND_TYPE[NUM_STANDS];                         // Stand Type Code  //FIXED TO 2 (6HI)
//
//    int NUM_PASSES;                                     // Number of passes - [-]
//    float LAST_ANN_THK;                                 // Last Annealing Thickness - [mm]
//    float ENTRY_THK;                                    // Entry Coil Thickness - [mm]
//    float ENTRY_WIDTH;                                  // Entry Coil Width - [mm]
//    float TARGET_THK;                                   // Target Coil Thickness (in case of recalculation this can be updated) - [mm]
//    float THK_TOL;                                      // Thickness tolerance. This is the rescaled tolerance taking into account the PDI
//                                                        // (i.e. TARGET_THK_PTOL, TARGET_THK_NTOL in BasePDI) and the process rules
//                                                        // (i.e. TRG_THK_PTOL, TRG_THK_NTOL in AGC Tolerance Practice of ProcessRule) - [%]
//    float INNER_DIAMETER;                               // Inner diameter for the entry coil. NOT USED – It is always 610 - [mm]
//    float OUTER_DIAMETER;                               // Entry Coil Outer Diameter Between [1000-2100] - [mm]
//    float TARGET_INNER_DIAMETER;                        // Target Inner diameter - [mm]
//    float WEIGHT;                                       // Coil Weight Max 27.6 Tons - [kg]
//    float LENGTH;                                       // Coil Length - [m]
//    float DENSITY;                                      // Material density [kg/m3]
//
//    int S_ROLL_OP_MODE;                                 // S-Roll Operation Mode - [-] (0= Deflector; 1= Bridle)             - NOT USED
//    float POR_TENSION;                                  // S_Roll Entry Tension (from Payoff Reel) if in Bridle Mode - [MPa] - NOT USED
//
//    int EN_PAPER;                                       // Use of paper for uncoiling     (first pass) (0=No; 1=Yes) [0,1]
//    float EN_PAPER_TENSION;                             // If EN_PAPER=1, Paper tension   (first pass) - [N]
////  float PAPER_DENSITY;                                // Paper density
//    float EN_PAPER_THK;                                 // If EN_PAPER=1, Paper thickness (first pass) - [mm]
//    float EN_PAPER_WIDTH;                               // If EN_PAPER=1, Paper width     (first pass) - [mm]
//
//    int EX_PAPER;                                       // Use of paper for recoiling     (last pass)  (0=No; 1=Yes) [0,1] - NOT USED
//    float EX_PAPER_TENSION;                             // If EX_PAPER=1, Paper tension   (last pass)  - [N]               - NOT USED
//    float EX_PAPER_THK;                                 // If EX_PAPER=1, Paper thickness (last pass)  - [mm]              - NOT USED
//    float EX_PAPER_WIDTH;                               // If EX_PAPER=1, Paper width     (last pass)  - [mm]              - NOT USED
//
////  int SHOTBLAST_MODE_ENAB;                            // Shotblast rolling mode enabled - (NEW)
//    float TAPER_OVER_TENS;                              // Taper over tension is obtained form the tension of the last pass with this percentage increment.	[%]
//    float TAPER_EXP_DIAM1;                              // Tension starts decreasing when the diameter reaches this value. This is a percentage wrt the inner diameter.	[%]
//    float TAPER_EXP_DIAM2;                              // Tension reaches the nominal value when the diameter reaches this value. This is a percentage wrt the inner diameter.	[%]
//
//    float IR_TAPER_LEN[NUM_STANDS];                     // Intermediate roll taper length - [mm] - NOT USED
//    int DEST_CODE_ID;                                   // Destination Code ID
//
//    //int PROD_TIME;                                    // Total Production Time - [s]
//    //int OPER_TIME;                                    // Total Operator Time - [s]
//    //int EN_SPOOL_TYPE;                                // Entry Spool
//    //int EX_SPOOL_TYPE;                                // Exit Spool
//
//    float SPARE[10];                                    // Spare
//
//  //float WELD_ROLLING_STRIP_SPEED;                     // Weld rolling strip speed [mpm]
//  //float WELD_POSITION_WINDOW;                         // Weld position window [m]
//  //int   WELDS_NUM;                                    // Number of welds inside output coil [-]
//  //struct WeldData_T WELD_DATA[MAX_NUM_WELDS];         // Weld data
//  //int TARGET_COIL_NUM;                                // target coils number
//  //struct TargetCoil_T CUT_SCHEDULE[MAX_NUM_TARGET_COILS]; // Cut schedule data
//
//    struct PassStp_T PASS_STP[MAX_NUM_PASSES];          // Pass setups
////  struct FlyingStp_T FLYING_STP;                      // Flying setup (NOT USED)
//};
struct CoilSetup_T
{
    int DISABLED_STAND;                                 // 1...N bitmask Disabled stand flags. 1 = Disabled 0 = Enabled  - NOT USED
    //int WORKING_MODE;                                   // Working Mode (Rolling/Skinpass/Recoiling)
    //int ROLLING_MODE;                                   // Rolling Mode Code (Bright / Shotblast) - NOT USED
    //int STAND_TYPE[NUM_STANDS];                         // Stand Type Code  //FIXED TO 2 (6HI)

    int NUM_PASSES;                                     // Number of passes - [-]  -- NOT IN LANDEF to be defined!! 
    //float LAST_ANN_THK;                                 // Last Annealing Thickness - [mm]
    float ENTRY_THK;                                    // Entry Coil Thickness - [mm]
    float ENTRY_WIDTH;                                  // Entry Coil Width - [mm]
    float TARGET_THK;                                   // Target Coil Thickness (in case of recalculation this can be updated) - [mm]
    float THK_TOL;                                      // Thickness tolerance. This is the rescaled tolerance taking into account the PDI
    // (i.e. TARGET_THK_PTOL, TARGET_THK_NTOL in BasePDI) and the process rules
    // (i.e. TRG_THK_PTOL, TRG_THK_NTOL in AGC Tolerance Practice of ProcessRule) - [%]
    float INNER_DIAMETER;                               // Inner diameter for the entry coil. NOT USED – It is always 610 - [mm]
    float OUTER_DIAMETER;                               // Entry Coil Outer Diameter Between [1000-2100] - [mm]
    //float TARGET_INNER_DIAMETER;                        // Target Inner diameter - [mm]
    float WEIGHT;                                       // Coil Weight Max 27.6 Tons - [kg]
    float LENGTH;                                       // Coil Length - [m]
    float DENSITY;                                      // Material density [kg/m3]

    int S_ROLL_OP_MODE;                                 // S-Roll Operation Mode - [-] (0= Deflector; 1= Bridle)             - NOT USED
    float POR_TENSION;                                  // S_Roll Entry Tension (from Payoff Reel) if in Bridle Mode - [MPa] - NOT USED

    int EN_PAPER;                                       // Use of paper for uncoiling     (first pass) (0=No; 1=Yes) [0,1]
    float EN_PAPER_TENSION;                             // If EN_PAPER=1, Paper tension   (first pass) - [N]
    float PAPER_DENSITY;                                // Paper density
    float EN_PAPER_THK;                                 // If EN_PAPER=1, Paper thickness (first pass) - [mm]
    float EN_PAPER_WIDTH;                               // If EN_PAPER=1, Paper width     (first pass) - [mm]

    int EX_PAPER;                                       // Use of paper for recoiling     (last pass)  (0=No; 1=Yes) [0,1] - NOT USED
    float EX_PAPER_TENSION;                             // If EX_PAPER=1, Paper tension   (last pass)  - [N]               - NOT USED
    float EX_PAPER_THK;                                 // If EX_PAPER=1, Paper thickness (last pass)  - [mm]              - NOT USED
    float EX_PAPER_WIDTH;                               // If EX_PAPER=1, Paper width     (last pass)  - [mm]              - NOT USED

    //  int SHOTBLAST_MODE_ENAB;                            // Shotblast rolling mode enabled - (NEW)
    float TAPER_OVER_TENS;                              // Taper over tension is obtained form the tension of the last pass with this percentage increment.	[%]
    float TAPER_EXP_DIAM1;                              // Tension starts decreasing when the diameter reaches this value. This is a percentage wrt the inner diameter.	[%]
    float TAPER_EXP_DIAM2;                              // Tension reaches the nominal value when the diameter reaches this value. This is a percentage wrt the inner diameter.	[%]

    //float IR_TAPER_LEN[NUM_STANDS];                     // Intermediate roll taper length - [mm] - NOT USED
    //int DEST_CODE_ID;                                   // Destination Code ID

    //int PROD_TIME;                                    // Total Production Time - [s]
    //int OPER_TIME;                                    // Total Operator Time - [s]
    //int EN_SPOOL_TYPE;                                // Entry Spool
    //int EX_SPOOL_TYPE;                                // Exit Spool

    float SPARE[10];                                    // Spare

    //float WELD_ROLLING_STRIP_SPEED;                     // Weld rolling strip speed [mpm]
    //float WELD_POSITION_WINDOW;                         // Weld position window [m]
    //int   WELDS_NUM;                                    // Number of welds inside output coil [-]
    //struct WeldData_T WELD_DATA[MAX_NUM_WELDS];         // Weld data
    //int TARGET_COIL_NUM;                                // target coils number
    //struct TargetCoil_T CUT_SCHEDULE[MAX_NUM_TARGET_COILS]; // Cut schedule data

    struct PassStp_T PASS_STP[MAX_NUM_PASSES];          // Pass setups
    //  struct FlyingStp_T FLYING_STP;                      // Flying setup (NOT USED)
};

struct ProductionData_T
{
    int IN_COIL_NO;                                     // Input Coil L2 identifier
    T_coil_id IN_COIL_ID;                               // Input Coil L1 identifier
    T_comb_id COMBINATION_ID;                           // Combination identifier  - NOT USED

    //int COIL_PART;                                      // First input coil part number (from coil head)
    int PROD_COIL_NUM;                                  // Output Coil L1 identifier
    int OUT_COIL_NO;                                    // Output Coil L2 identifier
    T_coil_id OUT_COIL_ID;                              // Output Coil L2 naming

    int SADDLE_CODE;                                    // Position code                          - NOT USED
    int PACKAGE_CODE;                                   // Packaging code                         - NOT USED
    int CIRC_STRAPS_NUM;                                // Circumferential straps number          - NOT USED
    float CIRC_STRAPS_DIST;                             // Circumferential straps distance - [mm] - NOT USED
    int RADIAL_STRAPS_NUM;                              // Radial straps number                   - NOT USED
};

struct LayerData_T
{
    T_alloy_id S_ALLOY_CODE;
    int   I_ALLOY_CODE;
    int   LAYER_NO;
    float LAYER_THK_PERC;

    float CHEM_ALUMINIUM;   // [%]
    float CHEM_ARSENIC;     // [%]
    float CHEM_SILVER;      // [%]
    float CHEM_BORON;       // [%]
    float CHEM_BISMUTH;     // [%]
    float CHEM_CARBON;      // [%]
    float CHEM_CADMIUM;     // [%]
    float CHEM_COBALT;      // [%]
    float CHEM_CHROMIUM;    // [%]
    float CHEM_COPPER;      // [%]
    float CHEM_IRON;        // [%]
    float CHEM_LITHIUM;     // [%]
    float CHEM_MAGNESIUM;   // [%]
    float CHEM_MANGANESE;   // [%]
    float CHEM_MOLYBDENUM;  // [%]
    float CHEM_NIOBIUM;     // [%]
    float CHEM_NICKEL;      // [%]
    float CHEM_PHOSPHORUS;  // [%]
    float CHEM_LEAD;        // [%]
    float CHEM_SULPHUR;     // [%]
    float CHEM_SELENIUM;    // [%]
    float CHEM_SILICON;     // [%]
    float CHEM_TIN;         // [%]
    float CHEM_TELLURIUM;   // [%]
    float CHEM_TITANIUM;    // [%]
    float CHEM_VANADIUM;    // [%]
    float CHEM_TUNGSTEN;    // [%]
    float CHEM_ZINC;        // [%]
    float CHEM_ZIRCONIUM;   // [%]
    float SPARE[9];
};

struct AlloyData_T
{
    T_mat_id MAT_GRADE_ID;                              // Material Grade Code 
    int GRADE_CODE;                                     // Grade code 

    int LAYERS_NUM;
    int SPARE1;
    int SPARE2;

    struct LayerData_T LAYER[MAX_NUM_LAYERS];           // Strip Layers from the upper one to the lower one
};

// L1L2 Data Structures
// -----------------------------------------------------------------------------
struct FeedbackSampleData_T
{
    float THK[NUM_STANDS+1];                            // Thickness (in rolling direction) - [mm]
    float GAUGEMETER_THK[NUM_STANDS+1];                 // Gaugemeter Thickness - [mm] //SB20210831 correction according to landf
    float GAP[NUM_STANDS];                              // Roll Gap Center Position (in rolling direction) - [mm]
    float DELTA_GAP[NUM_STANDS];                        // Delta Gap Correction (in rolling direction) - [mm] - from control respect to set
    float TRG_THK[NUM_STANDS];                          // Target exit thickness (order like GAP) - [mm]
    float FORCE[NUM_STANDS];                            // Total Rolling Force (order like GAP) - [kN]
    float DIFF_FORCE[NUM_STANDS];                       // Differential (DS-NDS) Total Rolling Force (order like GAP) - [kN]
    float MOTOR_TORQUE[NUM_STANDS+2];                   // Motor torque (in rolling direction) - [Nm]
                                                        //  - 0 -> Unwinding reel
                                                        //  - 1 -> Entry stand
                                                        //  - 2 -> Exit stand
                                                        //  - 3 -> Rewinding reel
    float MOTOR_CURRENT[NUM_STANDS+2];                  // Motor current (order like MOTOR_TORQUE) - [A]
    float MOTOR_POWER[NUM_STANDS+2];                    // Motor power (order like MOTOR_TORQUE) - [kW]
    float TILTING[NUM_STANDS];                          // Tilting (order like GAP) - [mm]
    float TEN[NUM_STANDS+1];                            // Tensions (order like THK) - [kN]
    float DIFF_TEN[NUM_STANDS+1];                       // Differential (DS-NDS) Tensions (order like THK) - [kN]                 - NOT USED
    float MILL_SPEED[NUM_STANDS];                       // Mill Speed (order like GAP) - [mpm]
    float STRIP_SPEED[NUM_STANDS+1];                    // Strip Speed (order like THK) - [mpm]
    float PAPER_TENS;                                   // Paper tension (0 if no paper) - [N]                                    - NOT USED
    float WRS[NUM_STANDS];                              // Work Roll Shifting (order like GAP) - [mm]                             - NOT USED
    float IRS[NUM_STANDS];                              // Intermediate Roll Shifting (order like GAP)                            - NOT USED
    float DWRS[NUM_STANDS];                             // Differential Work Roll Shifting (order like GAP) - [mm]                - NOT USED
    float DIRS[NUM_STANDS];                             // Differential Intermediate Roll Shifting (order like GAP) - [mm]        - NOT USED
    float WRB[NUM_STANDS];                              // Work Roll bendings (order like GAP) - [kN]
    float IRB[NUM_STANDS];                              // Intermediate roll bendings (order like GAP) - [kN]                     - NOT USED
    float DWRB[NUM_STANDS];                             // Differential work roll bendings DS-NDS (order like GAP) - [kN]         - NOT USED
    float DIRB[NUM_STANDS];                             // Differential intermediate roll bendings DS-NDS (order like GAP) - [kN] - NOT USED
    float FSLIP[NUM_STANDS];                            // Used forward slip (order like GAP) - [0,1]

    float SPRAY_SUPP_FLOW[NUM_STANDS];                  // Roll Coolant Water Mass Flow (in rolling direction) - [l/min]
    float SPRAY_SUPP_TEMP[NUM_STANDS];                  // Roll Coolant Water Temperature (in rolling direction) - [°C]
    float SPRAY_SUPP_PRES[NUM_STANDS];                  // Roll Coolant Water Pressure (in rolling direction) - [bar]
    float LUBRIC_OIL_FLOW[NUM_STANDS];                  // Lubrication Oil Mass Flow (in rolling direction) - [l/min]             - NOT USED

    float STRIP_WIDTH;                                  // Strip width measured by shapemeter - [mm]
    float STRIP_CENTERLINE_POS;                         // Strip offset from centerline measured by shapemeter (< 0 = DS; > 0 = OS) - [mm]

    float SHAPE[NUM_USED_SHAPE];                        // Shape measurement from shapemeter - [I-Units]  //SB20210831 correction according to landf
    float SHAPE_TRG[NUM_USED_SHAPE];                    // Target shape from L1 - [I-Units]				  //SB20210831 correction according to landf
    float TRG_SHAPE_BOW;                                // Target shape bow - [I-Units]
    float TRG_SHAPE_QB;                                 // Target shape quarter buckle - [I-Units]
    float STRIP_TEMP[NUM_STANDS+1];                     // Strip Temperature - [°C]                                               - NOT USED
    float ELONGATION[NUM_STANDS];                       // Elongation - [%]                                                       - NOT USED

	float HEAD_THICKNESS_PROFILE[3];                    // Triple Heads Profile Gauge Thickness                 [mm] - Convention: DS-Center-OS
	float EXT_HEAD_DIST_FROM_EDGE[2];                   // Profile Gauge External Head Distance from Strip Edge [mm] - Convention: DS-OS

    float WEDGE_IMS;                                    //Wedge measured by IMS - W40
	float CROWN_IMS;                                    //Crown measured by IMS - W40

    float SPARE1[NUM_STANDS+1];                         // Spare 
    float SPARE2[NUM_STANDS+1];                         // Spare 
    float SPARE3[NUM_STANDS+1];                         // Spare 
    float SPARE4[NUM_STANDS+1];                         // Spare 
    float SPARE5[NUM_STANDS+1];                         // Spare 
};

struct FeedbackSampleDataS_T
{
    float THK[NUM_STANDS+1];                            // Thickness (in rolling direction) - [mm]
    float GAP[NUM_STANDS];                              // Roll Gap Center Position (in rolling direction) - [mm]
    float TRG_THK[NUM_STANDS];                          // Target exit thickness (order like GAP) - [mm]
    float FORCE[NUM_STANDS];                            // Total Rolling Force (order like GAP) - [kN]
    float MOTOR_TORQUE[NUM_STANDS+2];					// Motor torque (in rolling direction) - [Nm]
                                                        //  - 0 -> Unwinding reel
                                                        //  - 1 -> Entry stand
                                                        //  - 2 -> Exit stand
                                                        //  - 3 -> Rewinding reel
    float MOTOR_CURRENT[NUM_STANDS+2];                  // Motor current (order like MOTOR_TORQUE) - [A]
    float MOTOR_POWER[NUM_STANDS+2];                    // Motor power (order like MOTOR_TORQUE) - [kW]
    float TILTING[NUM_STANDS];                          // Tilting (order like GAP) - [mm]
    float TEN[NUM_STANDS+1];                            // Tensions (order like THK) - [kN]
    float MILL_SPEED[NUM_STANDS];                       // Mill Speed (order like GAP) - [mpm]
    float STRIP_SPEED[NUM_STANDS+1];                    // Strip Speed (order like THK) - [mpm]
    float PAPER_TENS;                                   // Paper tension (0 if no paper) - [N] 
    float WRB[NUM_STANDS];                              // Work Roll bendings (order like GAP) - [kN]
    float FSLIP[NUM_STANDS];                            // Used forward slip (order like GAP) - [0,1]

    float SPRAY_SUPP_FLOW[NUM_STANDS];                  // Roll Coolant Water Mass Flow (in rolling direction) - [l/min]
    float SPRAY_SUPP_TEMP[NUM_STANDS];                  // Roll Coolant Water Temperature (in rolling direction) - [°C]
    float SPRAY_SUPP_PRES[NUM_STANDS];                  // Roll Coolant Water Pressure (in rolling direction) - [bar]

    float STRIP_WIDTH;                                  // Strip width measured by shapemeter - [mm]
    float STRIP_CENTERLINE_POS;                         // Strip offset from centerline measured by shapemeter (< 0 = DS; > 0 = OS) - [mm]

    float SHAPE[NUM_USED_SHAPE];                        // Shape measurement from shapemeter - [MPa]
    float SHAPE_TRG[NUM_USED_SHAPE];                    // Target shape from L1 - [MPa]
    float TRG_SHAPE_BOW;                                // Target shape bow - [I-Units]
    float TRG_SHAPE_QB;                                 // Target shape quarter buckle - [I-Units]
//  float SPARE1[NUM_STANDS+1];                         // Spare 
//  float SPARE2[NUM_STANDS+1];                         // Spare 
//  float SPARE3[NUM_STANDS+1];                         // Spare 
//  float SPARE4[NUM_STANDS+1];                         // Spare 
    float SPARE5[NUM_STANDS+1];                         // Spare 
};

struct RtcData_T
{
    float THK[NUM_STANDS+1];                            // Thickness  (order by rolling direction): 0 -> Entry Thk 1 -> Interstand Thk 2 -> Exit Thk	[mm]
    float MILL_SPEED[NUM_STANDS];                       // Mill Speed (order by rolling direction): 0 -> Entry stand 1 -> Exit stand					[mpm]
    float STRIP_SPEED[NUM_STANDS+1];                    // Strip Speed (order like THK) - [mpm]
    float FORCE[NUM_STANDS];                            // Total Rolling Force     (order like MILL_SPEED) - [kN]
    float MOTOR_TORQUE[NUM_STANDS];                     // Total Main Motor Torque (order like MILL_SPEED) - [Nm]
    float MOTOR_POWER[NUM_STANDS];                      // Total Main Motor Power  (order like MILL_SPEED) - [kW]

    float SPRAY_SUPP_FLOW[NUM_STANDS];                  // Roll Coolant Water Mass Flow   (order like MILL_SPEED) - [l/min]
    float SPRAY_SUPP_TEMP[NUM_STANDS];                  // Roll Coolant Water Temperature (order like MILL_SPEED) - [°C]
    float SPRAY_SUPP_PRES[NUM_STANDS];                  // Roll Coolant Water Pressure    (order like MILL_SPEED) - [bar]
//  float LUBRICATION_OIL_MASS_FLOW[NUM_STANDS];        // Lubrication oil mass flow - [l/min] C.A. TO BE ADDED (?)

    float ENTRY_BASIC_MAIN_STATUS[NUM_STANDS];                          // Entry Basic Cooling Main Valve Status (order like MILL_SPEED) - [%]
    float ENTRY_BASIC_NOZZLE_STATUS[NUM_STANDS][RTC_NUM_BASIC_NOZZLES]; // Entry Basic Cooling Nozzles Valves Statuses (from DS to OS - order like MILL_SPEED) - [%]

    float SELECT_MAIN_STATUS[NUM_STANDS];                               // Entry Selective Cooling Main Valve Status (order like MILL_SPEED) - [%]
    float SELECT_NOZZLE_STATUS[NUM_STANDS][RTC_NUM_SELECT_NOZZLES];     // Entry Selective Cooling Nozzles Valves Statuses (from DS to OS - order like MILL_SPEED) - [%]
    //float SEL_COOLING_STATUS[RTC_NUM_NOZZLES];                        // Selective Cooling Status (0-1) - [-]

    float EXIT_BASIC_MAIN_STATUS[NUM_STANDS];                           // Exit Basic Cooling Main Valve Status (order like MILL_SPEED) - [%] - NOT USED
    float EXIT_BASIC_NOZZLE_STATUS[NUM_STANDS][RTC_NUM_BASIC_NOZZLES];  // Exit Basic Cooling Nozzles Valves Statuses (from DS to OS - order like MILL_SPEED) - [%] - NOT USED

//  float EXIT_CENTRAL_BASIC_STATUS[NUM_STANDS];        // Exit Central      Zone Basic Cooling Valve Status (order like MILL_SPEED) - [%]
//  float EXIT_INTERM_BASIC_STATUS[NUM_STANDS];         // Exit Intermediate Zone Basic Cooling Valve Status (order like MILL_SPEED) - [%]
//  float EXIT_EXTERN_BASIC_STATUS[NUM_STANDS];         // Exit External     Zone Basic Cooling Valve Status (order like MILL_SPEED) - [%]

    //float EN_FLOW_DISTR[NUM_STANDS];                  // Entry Flow Distribution [%]
    //float EX_FLOW_DISTR[NUM_STANDS];                  // Exit Flow Distribution [%]
    //float STRIP_COOL_FLOW_DISTR[NUM_STANDS];          // Strip Cooling Flow Distribution [%]

    //float WRS[NUM_STANDS];                            // Work Roll Shifting (order like MILL_SPEED) - [mm]

    //float SPARE1[NUM_STANDS+1];                       // Spare
    //float SPARE2[NUM_STANDS+1];                       // Spare

    float SPARE1[NUM_STANDS];                           // Spare  // NH 01122021
    float SPARE2[NUM_STANDS];                           // Spare
    float SPARE3[NUM_STANDS];                           // Spare float SPARE3[NUM_STANDS+1];    // Spare
    float SPARE4[NUM_STANDS+1];                         // Spare
    float SPARE5[NUM_STANDS+1];                         // Spare
    float SPARE6[NUM_STANDS+1];                         // Spare
};

struct SaddlesTrk_T
{
    int SADDLE_CODE;        // Saddle Code
    int COIL_NO;            // Coil No
    int COIL_TYPE;          // Coil type: 1= input coil; 2 = output coil - NOT USED
};

// L2L1 Messages
// -----------------------------------------------------------------------------
// Event L2L1_WATCHDOG
struct L2L1_WatchDog_T
{
    DWORD MSG_CNT;                                      // Message counter
    int WCD_CNT;                                        // WatchDog counter 
    DWORD AUX_CNT;                                      // Auxiliary counter
};

// Event L2L1_DATETIME
struct L2L1_DateTime_T
{
    //DWORD change_counter;
    WORD change_counter;
    WORD spare;
    WORD spare0;
    WORD spare1;
    WORD spare2;
    WORD spare3;
//  WORD change_spare;
    struct DateTime_T data;
    //DWORD auxiliary_counter;
    WORD auxiliary_counter;
//  WORD aux_spare;
};

// Event L2L1_PLANT_DATA
struct L2L1_DeviceData_T
{
    WORD change_counter;
    WORD change_spare;
    int DEVICE_ID;                                      // 1 = Stand 1 from entry side 2 = Stand 2 from entry side 3 = POR 4 = Entry Reel 5 = Exit Reel	[-]
    float NOM_MOT_POWER;                                // Nominal motor power - [kW]
    float MAX_MOT_POWER;                                // Maximum motor power - [kW]
    float NOM_MOT_TORQUE;                               // Nominal motor torque - [kA]
    float NOM_MOT_CURRENT;                              // Nominal motor current - [kA]
    float BASE_MOT_RPM;                                 // Base motor rpm - [rpm]
    float MAX_MOT_RPM;                                  // Maximal motor rpm - [rpm]
    float SAFETY_FACTOR;                                // Safety factor - [%]
    float GEAR_RATIO1;                                  // Gear ratio 1. Convention: WR RPM= Gear ratio * Motor RPM	[-]
    float GEAR_RATIO2;                                  // Gear ratio 2. Convention: WR RPM= Gear ratio * Motor RPM	[-]
    float GEAR_RATIO3;                                  // Gear ratio 2. Convention: WR RPM= Gear ratio * Motor RPM	[-]
    float SPARE[10];                                    // Spare
    WORD auxiliary_counter;
    WORD aux_spare;
};

// Event L2L1_ROLL_DATA
struct L2L1_RollData_T
{
    WORD change_counter;
    WORD spare;
    WORD spare0;
    WORD spare1;
    WORD spare2;
    WORD spare3;
    struct RollData_T data;
    WORD auxiliary_counter;
};

// Event L2L1_PRODUCTION_LIST
struct L2L1_ProductionList_T
{
    WORD change_counter;
    WORD spare;
    WORD spare0;
    WORD spare1;
    WORD spare2;
    WORD spare3;
    struct IdentifData_T data[L2L1_PRODUCTION_LIST_DIM];
    WORD auxiliary_counter;
};

// Event L2L1_IDENTIF_DATA
struct L2L1_IdentifData_T
{
    WORD change_counter;
    WORD spare;
    WORD spare0;
    WORD spare1;
    WORD spare2;
    WORD spare3;
//  WORD change_spare;
    struct IdentifData_T data;
    WORD auxiliary_counter;
    //DWORD auxiliary_counter;
//  WORD aux_spare;
};

// Event L2L1_SETUP
struct L2L1_CoilSetup_T
{
    WORD MSG_CNT; // Message counter
    WORD spare;
    WORD spare0;
    WORD spare1;
    WORD spare2;
    WORD spare3;
    struct SetupHeader_T SETUP_HEADER;                 // Setup Header
    struct CoilSetup_T	NEXT_COIL_STP;                 // Next coil setup
    WORD AUX_CNT;                                      // Message auxiliary counter
};

// Event L2L1_PRODUCTION_DATA
struct L2L1_ProductionData_T
{
    WORD change_counter;
    WORD spare;
    WORD spare0;
    WORD spare1;
    WORD spare2;
    WORD spare3;
    struct ProductionData_T data;
    WORD auxiliary_counter;
};

// Event L2L1_ALLOY_DATA
struct L2L1_AlloyData_T
{
    WORD change_counter;
    WORD change_spare;
    struct AlloyData_T data;
    WORD auxiliary_counter;
    WORD aux_spare;
};

// L1L2 Messages Structures
// -----------------------------------------------------------------------------
// Event L1L2_STRETCH_DONE
struct L1L2_StretchDone_T
{
    int EVENT_COUNTER;                                  // Event counter [-]
    int MESSAGE_CODE;                                   // Message Code: 0=calibration done, 1=zeroing done
    int STAND_NO;                                       // Physical Stand Index - [-]
    float SHIFTING_POS;                                 // Shifting Position    - [mm]
    float POS_DS;                                       // Zeroing Position DS  - [mm]
    float POS_NDS;                                      // Zeroing Position NDS - [mm]
    float POS_DS_WITHOUT_STRETCH;                       // Zeroing Position without stretch DS  - [mm]
    float POS_NDS_WITHOUT_STRETCH;                      // Zeroing Position without stretch NDS - [mm]
    float FORCE_DS;                                     // Zeroing Force DS  - [kN]
    float FORCE_NDS;                                    // Zeroing Force NDS - [kN]
    int SPARE;
};

// Event L1L2_STRETCH_CURVE
struct L1L2_StretchCurve_T
{
    int STAND_NO;                                       // Physical Stand Index - [-]
    int CALIBRATION_ID;                                 // Calibration identifier
    int STRETCH_DIRECTION;                              // Stretch sequence direction (1= Forward; 2= Reverse) - [-]
    float SHIFTING_POS;                                 // Shifting Position [mm]
    int NUM_STRETCH_POINTS;                             // Number of points of the stretch curve - [-]
    float FORCE_DS[MAX_NUM_STRETCH];                    // Force per side DS - from L1 [kN]
    float MEAS_STRETCH_DS[MAX_NUM_STRETCH];             // Measured stretch DS - from L1 [mm]
    float FORCE_NDS[MAX_NUM_STRETCH];                   // Force per side NDS - from L1 [kN]
    float MEAS_STRETCH_NDS[MAX_NUM_STRETCH];            // Measured stretch NDS - from L1 [mm]
};

// Event L1L2_ROLL_DATA_REQUEST
struct L1L2_RollDataReq_T
{
    int stand_no;                                       // Physical Stand index
    int stand_type;                                     // Stand Type (0= disabled; 1= 4-high; 2= Z-High)
    float spare[6];                                     // Spare
};

// Event L1L2_ROLL_CHANGE_REPORT
struct L1L2_RollChangeReport_T
{
    T_roll_id roll_id[MAX_NUM_ROLLS];                   // Roll(s) ID (order: from upper to lower roll)
//  T_pair_id pair_id[MAX_NUM_ROLLS];                   // Pair ID
    float diameter[MAX_NUM_ROLLS];                      // Diameter(s) (order: from upper to lower roll) - [mm]
    int roll_change_start_dt;                           // Sequence start datetime - [s]
    int roll_change_stop_dt;                            // Sequence stop  datetime - [s]
    int l2_enabled_again;                               // Level 2 enabled again flag
    int roll_change_status;                             // Roll change status : 0 = completed; 1 = dismounted.
    int stand_no;                                       // Physical Stand Number
    int stand_type;                                     // Stand Type (0= disabled; 1= 4-high; 2= Z-High)
    float spare1[6];                                    // Spare
    float spare2[6];                                    // Spare
    float spare3[6];                                    // Spare
};

// Event L1L2_IDENTIF_MSG
struct L1L2_IdentifMessage_T
{
    int COIL_NO;                                        // Input coil L2 identifier
    T_coil_id COIL_ID;                                  // Input coil L1 identifier
    T_comb_id COMBINATION_ID;                           // Combination identifier       //NOT USED
    //int MESSAGE_CODE;                                 // Identification message code: -1=error; 0=request; 1=confirm; 2=update
    //int ERROR_CODE;                                   // Identification error code
    //int POSITION_CODE;                                // Input coil position code
    //float SPARE[10]; 
	T_prod_order PROD_ORDER;                            // Production order   
	T_op_step OP_STEP;                                  // Operation step 
	T_mat_id MATERIAL_NUM;                              // Material number    
	T_alloy_id ALLOY_CODE;                              // Alloy code 
	T_alloy_id ALLOY_CODE_UNS;                          // Alloy code UNS
    float THICKNESS;                                    // Coil entry thickness [mm]
    float WIDTH;                                        // Coil entry width [mm]
	float DENSITY;                                      // Coil density [kg/m3]   
	float HARDNESS;									    // Coil hardness [HB]    
    float EXT_DIAMETER;                                 // External diameter [mm]
    float WEIGHT;                                       // Coil weight [kg]
    float LENGTH;                                       // Coil length [m]
    float TARGET_THICKNESS;                             // Target thickness [mm]
    float TARGET_THICKNESS_PTOL;                        // Target thickness positive tolerance [mm]
    float TARGET_THICKNESS_NTOL;                        // Target thickness negative tolerance [mm]
	float PAPER_THICKNESS;							 	// Paper thickness [mm]  
	float PAPER_WIDTH;                                  // Paper width [mm]    

    //float INT_DIAMETER;                               // Internal diameter [mm]
    //int PAPER;                                        // Target Paper              // NOT USED
    //int SOURCE_CODE;                                  // Input Coil source code
    //int POSITION_CODE;                                // Input Coil position code
    //int WORKING_MODE;                                 // Working Mode
    //int AGC_CON_MODE;                                 // AGC Control Mode          // NOT USED
    float SPARE[9];                                     // Spare
};

// Event L1L2_COIL_REJECT
struct L1L2_CoilReject_T
{
    int COIL_NO;                                        // Input coil L2 identifier
    T_coil_id COIL_ID;                                  // Input coil L1 identifier
    T_comb_id COMBINATION_ID;                           // Combination identifier       //NOT USED
    int COIL_PART;                                      // Input coil part number       //NOT USED
    float REMAIN_CALC_LENGTH;                           // Remaining calculated length - [m]
    int REJECT_MODE;                                    // Reject mode: 0= coil delete from l1 tracking; 1= full reject; 2= partial reject; 3= pup coil
    int REJECT_CODE;                                    // Reject reason code
    char OPERATOR_REMARK[50];                           // Operator remark

  //float SPARE[10];                                    // Spare
};

// Event L1L2_SETUP_REQ
struct L1L2_OnlineSetupReq_T
{
    int IN_COIL_NO;                                     // Input Coil No
    T_coil_id IN_COIL_ID;                               // Input Coil ID

    //int SETUP_TYPE;                                   // 1 = threading required; 2 = threading not required - TANDEM MILL ONLY
    //float TRIMMED_WIDTH_TRG;                          // Trimmed entry width target - [mm]
	int CURRENT_PASS_NO;								  // Current pass number

    float MEAS_ENTRY_WDT;                               // Measured Entry Coil Width - [mm]
    float MEAS_OUTER_DIAM;                              // Measured Entry Coil Outer Diameter - [mm]
    float MEAS_ENTRY_WEIGHT;                            // Measured Entry Weight - [kg]

    //float SPEED_UP_RATE;                              // Target speed-up rate  - [mpm/s] - CONTINUOUS MILL ONLY
    //float SLOW_DOWN_RATE;                             // Target slow-down rate - [mpm/s] - CONTINUOUS MILL ONLY
    //float MILL_CUT_SPEED_TRG;                         // Target cut exit speed - [mpm]   - CONTINUOUS MILL ONLY
    //int SHOTBLAST_MODE;                               // 0 = normal rolling, 1 = shotblast rolling - TANDEM MILL ONLY

    int USE_MEASURE;                                    // Bitmask: 1 = use measured width, 2 = use measured diameter, 3 = use measured weight
    int DISABLED_STAND;                                 // 1...N bitmask. Disabled stand flags. 1 = Disabled 0 = Enabled	[-] 

    int AGC_CONTROL_MODE[NUM_STANDS];                   // AGC Control Mode        // NOT USED
    int TEMPER_MODE[NUM_STANDS];                        // Temper Mode (Dry/Wet)   // NOT USED

    //int SHIFTING_ENABLED;                             // Intermediate/Work Roll Shifting Enabled // FIXED TO 0 - NOT USED
    //float IRS_FROM_L1;                                // IRS ref from Level 1 - NOT USED

	//int CROSS_PROFILE_FLAG;                           // Cross profile flag : 0 = do not use measure (use estimated values), 1 = use measure
	//int CROWN_TYPE;                                   // Crown type      [mm] - measuring head position from strip edge
	//float ESTIMATED_CROWN;                            // Estimated crown [µm]
	//float ESTIMATED_WEDGE;                            // Estimated wedge [µm]

    float SPARE[10];                                    // Spare
};

// Event L1L2_BEGINNING_OF_PASS
struct L1L2_BeginPass_T
{
    int IN_COIL_NO;                                     // Input Coil No
    T_coil_id IN_COIL_ID;                               // Input Coil ID
    int PASS_NO;                                        // Pass number
    int LAST_PASS_FLAG;                                 // Last pass flag
    int LAST_ROLLING_PASS_FLAG;                         // Last rolling (i.e. not recoiling) pass flag
    int DISABLED_STAND;                                 // Disabled stand bitmask (1 = Disabled, 0 = Enabled) - [-]  - NOT USED
    int UNCOILER_ID;                                    // Uncoiler position code
    int RECOILER_ID;                                    // Recoiler position code

    float SPARE[10];                                    // Spare
};

// Event L1L2_END_SPEED_UP
struct L1L2_EndSpeedUp_T                                // not used
{
    int IN_COIL_NO;                                     // Input Coil No
    T_coil_id IN_COIL_ID;                               // Input Coil ID
    int PASS_NO;                                        // Pass number
    int LAST_PASS_FLAG;                                 // Last pass flag
    int LAST_ROLLING_PASS_FLAG;                         // Last rolling (i.e. not recoiling) pass flag
    int DISABLED_STAND;                                 // 1...N bitmask.  Disabled stand flags. 1 = Disabled 0 = Enabled	[-]  - NOT USED
    int UNCOILER_ID;                                    // Uncoiler position code
    int RECOILER_ID;                                    // Recoiler position code

    float SPARE[10];                                    // Spare
};

// Event L1L2_BEGIN_SLOW_DOWN
struct L1L2_BeginSlowDown_T                             // used for processmonitor
{
    int IN_COIL_NO;                                     // Input Coil No
    T_coil_id IN_COIL_ID;                               // Input Coil ID
    int PASS_NO;                                        // Pass number
    int LAST_PASS_FLAG;                                 // Last pass flag
    int LAST_ROLLING_PASS_FLAG;                         // Last rolling (i.e. not recoiling) pass flag
    int DISABLED_STAND;                                 // 1...N bitmask.  Disabled stand flags. 1 = Disabled 0 = Enabled	[-]  - NOT USED
    int UNCOILER_ID;                                    // Uncoiler position code
    int RECOILER_ID;                                    // Recoiler position code

    float SPARE[10];                                    // Spare
};

// Event L1L2_END_OF_PASS
struct L1L2_EndOfPass_T
{
    int IN_COIL_NO;                                     // Input Coil No
    T_coil_id IN_COIL_ID;                               // Input Coil ID
    int PASS_NO;                                        // Sequential number of the pass - [-]
    int LAST_PASS_FLAG;                                 // Last pass flag
    int LAST_ROLLING_PASS_FLAG;                         // Last rolling (i.e. not recoiling) pass flag
    int DISABLED_STAND;                                 // 1...N bitmask.  Disabled stand flags. 1 = Disabled 0 = Enabled	[-]  - NOT USED
    int UNCOILER_ID;                                    // Uncoiler position code
    int RECOILER_ID;                                    // Recoiler position code

    //int HGC_MODE[NUM_STANDS];           // BOHLER     // HGC Mode (0 = Big Cylinder; 1= Small Cylinder)
    int AGC_CONTROL_MODE[NUM_STANDS];                   // AGC Control Mode
    int OP_MODE_EN;                                     // Entry Operation Mode - [-] - NOT USED
    int OP_MODE_EX;                                     // Exit Operation Mode - [-]  - NOT USED
    //int OP_MODE_STAND;                                // Stand Operation Mode - [-]
    float LENGTH_ROLLED[NUM_STANDS];                    // Length rolled (for roll data update) - [m]

	//float HEAD_SCRAP_LENGTH;                          // Head scrap length [mm]
	//float TAIL_SCRAP_LENGTH;                          // Tail scrap length [mm]
	//float HEAD_SCRAP_WEIGHT;                          // Head scrap weight [kg]
	//float TAIL_SCRAP_WEIGHT;                          // Tail scrap weight [kg]

    float SPARE[10];                                    // Spare
};

// Event L1L2_COIL_DIVIDED
struct L1L2_CoilDivided_T
{
    int IN_COIL_NO;                                     // Input Coil No
    T_coil_id IN_COIL_ID;                               // Input Coil ID
    int PASS_NO;                                        // Sequential number of the pass - [-]

    int LAST_PASS_FLAG;                                 // Last pass flag
    int LAST_ROLLING_PASS_FLAG;                         // Last rolling (i.e. not recoiling) pass flag
    int DISABLED_STAND;                                 // 1...N bitmask.  Disabled stand flags. 1 = Disabled 0 = Enabled	[-]  - NOT USED
    int UNCOILER_ID;                                    // Uncoiler position code
    int RECOILER_ID;                                    // Recoiler position code

    //int HGC_MODE[NUM_STANDS];           // BOHLER     // HGC Mode (0 = Big Cylinder; 1= Small Cylinder)
    int AGC_CONTROL_MODE[NUM_STANDS];                   // AGC Control Mode
    int OP_MODE_EN;                                     // Entry Operation Mode - [-]  - NOT USED
    int OP_MODE_EX;                                     // Exit Operation Mode - [-]   - NOT USED
    //int OP_MODE_STAND;                                // Stand Operation Mode - [-]
    float LENGTH_ROLLED[NUM_STANDS];                    // Length rolled (for roll data update) - [m]

    int PROD_COIL_NUM;                      // NEW      // Output coil sequence inside input combination
    int CUT_CODE;                                       // Cut code: 0 = Unexpected cut, 1 = Production cut, 2 = Scrap cut
    int CUT_TYPE;                           // NEW      // Cut type: 1 = Internal cut, 2 = Cut on weld, 3 = Tail cut

    float SPARE[10];                                    // Spare
};

// Event L1L2_PASS_SCHED_RECALC_REQ
struct L1L2_SetupRecalcReq_T
{
    int IN_COIL_NO;                                     // Input Coil No
    T_coil_id IN_COIL_ID;                               // Input Coil ID
    int CURR_PASS;                                      // Pass number of the current pass or the last executed pass.	[-]
    int REC_PASS;                                       // Pass number from which execute the recalculation	[-]
    float LAST_THK;                                     // Exit thickness of the pass preceding the pass from which to recalculate the setup.	[mm]
    float TRG_THK;                                      // Target thickness	[mm]
    int DISABLED_STAND;                                 // Disabled stand bitmask (1 = Disabled, 0 = Enabled) - [-]

    //int SHIFTING_ENABLED;                             // Intermediate/Work Roll Shifting Enabled - NOT USED
    //float IRS_FROM_L1;                                // IRS ref from Level 1 - NOT USED

    float SPARE[10];                                    // Spare
};

// Event L1L2_PRODUCTION_EVENT
struct L1L2_ProductionEvent_T
{
    int IN_COIL_NO;                                     // Input Coil No
    T_coil_id IN_COIL_ID;                               // Input Coil ID
    T_comb_id COMBINATION_ID;                           // Combination identifier  - NOT USED
    //int COIL_PART;                                    // First input coil part number (from coil head)
    int PROD_COIL_NUM;                                  // Output coil sequence inside input combination
    int RECOILER_ID;                                    // Recoiler position code

    float COIL_LENGTH;                                  // Coil length (only for the last pass) - [m]
    float CALC_WEIGHT;                                  // Calculated weight (only for the last pass) - [kg]
    float EXT_DIAMETER;                                 // External diameter (only for the last pass) - [mm]
    float INT_DIAMETER;                                 // Internal diameter (only for the last pass) - [mm]
    float HEAD_SCRAP;                                   // Length of (unsampled) head scrap - [m]
    float TAIL_SCRAP;                                   // Length of (unsampled) tail scrap - [m]
    int   TAIL_SCRAP_FLAG;                              // Tail scrap cut flag (0=No; 1=Yes) [0,1]

    //float HEAD_SCRAP_DIAM;                              // Head out-of-gauge diameter - [mm]
    //int   WELDS_NUM;                                    // Number of welds inside output coil [-]
    //struct WeldData_T WELD_DATA[MAX_NUM_WELDS];         // Weld data

    float SPARE[10];                                    // Spare
};

// Event L1L2_WEIGHT_EVENT
struct L1L2_WeightEvent_T
{
    int IN_COIL_NO;                                     // Input Coil No
    T_coil_id IN_COIL_ID;                               // Input Coil ID
    T_comb_id COMBINATION_ID;                           // Combination identifier - NOT USED
    int COIL_PART;                                      // First input coil part number (from coil head)
    int PROD_COIL_NUM;                                  // Output coil sequence inside input combination
    int OUT_COIL_NO;                                    // Produced Coil No
    T_coil_id OUT_COIL_ID;                              // Produced Coil ID

    float MEAS_WEIGHT;                                  // Measured weight - [kg]
    int WEIGHING_DT;                                    // Weighing datetime

    int PACKAGE_CODE;                                   // Packaging code
    int CIRC_STRAPS_NUM;                                // Circumferential straps number           - NOT USED
    float CIRC_STRAPS_DIST;                             // Circumferential straps distance - [mm]  - NOT USED
    int RADIAL_STRAPS_NUM;                              // Radial straps number                    - NOT USED

    float SPARE[10];                                    // Spare
};

// Event L1L2_STOPPAGE
struct L1L2_Stoppage_T
{
    char STOPPAGE_REASON[STOPPAGE_REASON_SZ_L1];        // Stoppage reason
    int START_STOP;                                     // 1=Start Stoppage;  2=Stop Stoppage
    int STOPPAGE_CODE;                                  // Stoppage code:
                                                        //  - 10 = normal stop
                                                        //  - 20 = strip breakage
                                                        //  - 30 = fast stop
                                                        //  - 40 = emergency stop
                                                        //  - 50 = other reason
    int SPARE1;
    int SPARE2;
    int SPARE3;
};

// Event L1L2_DYNDATA
struct L1L2_DynamicData_T
{
    T_coil_id CURR_IN_COIL_ID;                          // Current Input Coil ID
    int CURR_IN_COIL_NO;                                // Current Input Coil No
    T_coil_id NEXT_IN_COIL_ID;                          // Next Input Coil ID - NOT USED
    int NEXT_IN_COIL_NO;                                // Next Input Coil No - NOT USED
    int WELD_POSITION;                                  // Weld position      - NOT USED

    int PASS_NO;                                        // Sequential pass number of the coil currently rolled
    int LAST_PASS_FLAG;                                 // Last pass flag
    int LAST_ROLLING_PASS_FLAG;                         // Last rolling (i.e. not recoiling) pass flag

    float CPL_TARGET_SPEED;                             // CPL Target Speed - [mpm]        - NOT USED
    float ACCUMULATOR_EXIT_TEN;                         // Accumulator Exit Tension - [kN] - NOT USED
    float ACCUMULATOR_STRIP_LENGTH;                     // Accumulator Strip Length - [m]  - NOT USED
    float ACCUMULATOR_STATUS;                           // Accumulator Status - [%]        - NOT USED

    int LEV2_EN;                                        // Level 2 enabling (0=Disabled; 1=Enabled)
    int METAL_IN_STAND;                                 // 1...N bitmask Stand used flags
    int DISABLED_STAND;                                 // 1...N bitmask Disabled stand flags (0=Disabled; 1=Enabled)
    int THREAD_STAND;                                   // 1...N bitmask Stand in threading status flags (0=Threading setup is not anymore applied; 1=Threading setup is applied)

    int MILL_STATUS;                                    // Mill Status Bitmask
    int STAND_STATUS;                                   // Stand Status Bitmask
    int MEAS_DEVICE_STS;                                // Measuring Device Status Bitmask
    int AGC_STS;                                        // AGC status (0=AGC off; 1=AGC on)
    int AFC_STS;                                        // AFC status (0=AFC off; 1=AFC on)

    int TIME_FROM_THREADING;                            // Time from threading of the current coil (if any), otherwise 0 is expected - [msec]
    float SAMPLE_OFFSET;                                // Offset from the head of the coil of material already rolled - [m]
    float SAMPLE_EN_OFFSET;                             // Offset from the head of the coil of material uncoiled - [m]

    float SPARE[10];                                    // Spare

    struct FeedbackSampleData_T FeedbackSampleData;
};

// Event L1L2_DYNDATA_S
//struct L1L2_DynamicDataS_T
//{
//    int CURR_IN_COIL_NO;                              // Current Input Coil No
//    T_coil_id CURR_IN_COIL_ID;                        // Current Input Coil ID
//    int NEXT_IN_COIL_NO;                              // Next Input Coil No - NOT USED
//    T_coil_id NEXT_IN_COIL_ID;                        // Next Input Coil ID - NOT USED
//    int WELD_POSITION;                                // Weld position - NOT USED
//
//    int PASS_NO;                                      // Sequential pass number of the coil currently rolled
//    int LAST_PASS_FLAG;                               // Last pass flag
//    int LAST_ROLLING_PASS_FLAG;                       // Last rolling (i.e. not recoiling) pass flag
//
//    int LEV2_EN;                                      // Level 2 enabling (0=Disabled; 1=Enabled)
//    int METAL_IN_STAND;                               // 1...N bitmask Stand used flags
//    int DISABLED_STAND;                               // 1...N bitmask Disabled stand flags (0=Disabled; 1=Enabled) - NOT USED
//    int THREAD_STAND;                                 // 1...N bitmask Stand in threading status flags (0=Threading setup is not anymore applied; 1=Threading setup is applied)
//
//    int MILL_STATUS;                                  // Mill Status Bitmask
//    int STAND_STATUS;                                 // Stand Status Bitmask
//    int MEAS_DEVICE_STS;                              // Measuring Device Status Bitmask
//    int AGC_STS;                                      // AGC status (0=AGC off; 1=AGC on)
//    int AFC_STS;                                      // AFC status (0=AFC off; 1=AFC on)
//
//    int TIME_FROM_THREADING;                          // Time from threading of the current coil (if any), otherwise 0 is expected - [msec]
//    float SAMPLE_OFFSET;                              // Offset from the head of the coil of material already rolled - [m]
//    float SAMPLE_EN_OFFSET;                           // Offset from the head of the coil of material uncoiled - [m]
//
//    float SPARE[2];                                   // Spare
//
//    struct FeedbackSampleDataS_T FeedbackSampleDataS;
//};

// Event L1L2_THERMALDATA
struct L1L2_ThermalData_T
{
    T_coil_id CURR_IN_COIL_ID;                          // Current Input Coil ID
    int CURR_IN_COIL_NO;                                // Current Input Coil No
    T_coil_id NEXT_IN_COIL_ID;                          // Next Input Coil ID    (NOT USED)
    int NEXT_IN_COIL_NO;                                // Next Input Coil No    (NOT USED)
    int WELD_POSITION;                                  // Weld position - [-]   (NOT USED)

    int PASS_NO;                                        // Sequential pass number of the coil currently rolled	[-]
    int LAST_PASS_FLAG;                                 // Last pass flag
    int LAST_ROLLING_PASS_FLAG;                         // Last rolling (i.e. not recoiling) pass flag

    float CPL_TARGET_SPEED;                             // CPL Target Speed - [mpm]        (NOT USED)
    float ACCUMULATOR_EXIT_TEN;                         // Accumulator Exit Tension - [kN] (NOT USED)
    float ACCUMULATOR_STRIP_LENGTH;                     // Accumulator Strip Length - [m]  (NOT USED)
    float ACCUMULATOR_STATUS;                           // Accumulator Status - [%]        (NOT USED)

    int LEV2_EN;                                        // Level 2 enabling (0=Disabled; 1=Enabled)
    int METAL_IN_STAND;                                 // 1...N bitmask Stand used flags
    int DISABLED_STAND;                                 // 1...N bitmask Disabled stand flags (0=Disabled; 1=Enabled)    (NOT USED)
    int THREAD_STAND;                                   // 1...N bitmask Stand in threading status flags (0=Threading setup is not anymore applied; 1=Threading setup is applied)

    int MILL_STATUS;                                    // Mill Status Bitmask
    int STAND_STATUS;                                   // Stand Status Bitmask
    int MEAS_DEVICE_STS;                                // Measuring Device Status Bistmask
    int AGC_STS;                                        // AGC status (0 = AGC off; 1 = AGC on)
    int AFC_STS;                                        // AFC status (0 = AFC off; 1 = AFC on) - C.A. 20120203 - NEW

    int TIME_FROM_THREADING;                            // Time from threading of the current coil (if any) in mseconds. Otherwise 0 is expected - [msec]
    float SAMPLE_OFFSET;                                // Offset from the head of the coil of material already rolled - [m]
    float SAMPLE_EN_OFFSET;                             // Offset from the head of the coil of material uncoiled - [m]
//  int TOTAL_MILL_POWER;                  // BOHLER    // Total mill electrical power - [kWh]

    float SPARE[10];                                    // Spare

    struct RtcData_T RtcData;
};

// Event L1L2_IN_SADDLES_TRK
struct L1L2_InSaddlesTrk_T
{
    struct SaddlesTrk_T SaddlesTrk[MAX_NUM_SADDLES];
    WORD Spare[6];
};

// Event L1L2_OUT_SADDLES_TRK
struct L1L2_OutSaddlesTrk_T
{
    struct SaddlesTrk_T SaddlesTrk[MAX_NUM_SADDLES];
    WORD Spare[6];
};

// Event L1L2_CROSS_PROFILE
struct L1L2_CrossProfile_T
{
	int IN_COIL_NO;											// Input coil L2 identifier
	T_coil_id IN_COIL_ID;									// Input Coil ID

	float CROWN[MAX_NUM_MEAS];								// Strip crown   - [µm]
	float WEDGE[MAX_NUM_MEAS];								// Strip wedge   - [µm]
	float EDGE_POS[MAX_NUM_MEAS];							// Edge position - [mm]
	int   CROSS_PROFILE_MEAS;								// Number of measurements made by cross profile (max 128)
	float CROSS_PROFILE_DIST;								// Distance btw two measurements in cross profile   - [mm]
	float CROSS_PROFILE_START_POS;							// Start position of measurements in cross profile  - [mm]
	float CROSS_PROFILE_THK_VALUE[MAX_NUM_PROFILE_VALUES];	// Array of thickness measurements in cross profile - [µm]

	float SPARE[10];										// Spare
};

#endif