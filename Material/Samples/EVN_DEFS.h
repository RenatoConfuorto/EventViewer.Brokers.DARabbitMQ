/*******************************************************************************
*                            DANIELI AUTOMATION                                *
*------------------------------------------------------------------------------*
*                                                                              *
* FILE:                                                                        *
* EVN_DEFS.h                                                                   *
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
#ifndef __EVN_DEFS
#define __EVN_DEFS 1

#include "COM_DEFS.h"

// Events L2->L2

//		Event Name						Event Code		Source				Destination				Comments								Data Structure
//____________________________________________________________________________________________________________________________________________________________________
//#define L2L2_IDENTIF_DATA               2151            // from REP/WMS/ICS to DSN (to PWS not used)
#define L2L2_IDENTIF_REQUEST            2470            // PWS/Report       ->	DataSend            Request to send identif. data to L1     L2L2_IdentifRequest_T
#define L2L2_YSCOEFF_REQ                2010            // PWS              ->	MathModel           Request of computing the YS curve       L2L2_YSCoeffReq_T
#define L2L2_YSCOEFF_RES                2020            // MathModel        ->	PWS                 YS Curve computation executed           L2L2_YSCoeff_T
#define L2L2_ONLINE_SETUP_REQ           2021            // SampleData       ->	MathModel           Online setup request                    L2L2_OnlineSetupReq_T
#define L2L2_FLYING_SETUP_REQ           2022            // SampleData       ->	MathModel           Flying setup request                    L2L2_OnlineSetupReq_T
//#define L2L2_WELD_EVENT                 2023            // SampleData       ->  Report              Weld event message                      L2L2_WeldEvent_T
#define L2L2_BEGIN_OF_PASS              2024            // SampleData       ->	Report              Begin of pass message                   L2L2_BeginOfPass_T
#define L2L2_END_OF_THREADING           2025            // SampleData       ->	MathModel           End threading message                   L2L2_EndThreading_T
#define L2L2_END_SPEED_UP               2026            // SampleData       ->	Report              End speed up message                    L2L2_EndSpeedUp_T
#define L2L2_SLOW_DOWN                  2027            // SampleData       ->	MathModel           Begin slow down message                 L2L2_SlowDown_T
#define L2L2_END_OF_PASS                2028            // SampleData       ->	Report              End of pass message                     L2L2_EndOfPass_T
#define L2L2_COIL_DIVIDED               2029            // SampleData       ->	Report              Coil divided message                    L2L2_CoilDivided_T
#define L2L2_COIL_REPORT                2030            // SampleData       ->	StatData            Coil quality report message             L2L2_CoilReport_T
#define L2L2_ENTRY_COIL_REPORT          2031            // SampleDataEntry  ->	StatDataEntry       Coil quality report message             L2L2_EntryCoilReport_T
#define L2L2_PRODUCTION_EVENT           2032            // Report           ->  DataSend            Coil production event                   L2L2_ProductionEvent_T

#define L2L2_ROLL_CHANGE_CONFIRM        2100            // PWS              ->	RTCM                Work roll change                        L2L2_RollChangeConfirm_T
#define L2L2_ROLL_CHANGE                2110            // PWS              ->	RollData            Stand roll change                       L2L2_RollChange_T
#define L2L2_ROLL_CHANGE_WARNING        2112            // Roll change message to PWS               if Level 1 roll data are different from Level 2 roll data
#define L2L2_ROLL_CHANGE_REPORT         2113            // Roll change message to PWS
#define L2L2_ROLL_CHANGE_ACK            2114            // RollData         ->	PWS                 Stand roll change acknowledge           L2L2_RollChangeAck_T
#define L2L2_ROLL_CHANGE_INFO           2116            // PWS              ->  RollData            Roll status change information          L2L2_RollInfoReport_T

#define L2L2_ROLL_DATA_REQ              2314            // Roll data request from PWS to L3
#define L2L2_ROLL_DATA_ANS              2315            // Roll data answer  from Sentry to PWS

#define L2L2_OFFLINE_SETUP_REQ          2120            // PWS              ->	MathModel           Offline setup request                   L2L2_OfflineSetupReq_T
#define L2L2_OFFLINE_SETUP_FLAT_REQ     2121            // PWS              ->	MathModel           Offline flatness setup request          L2L2_OfflineSetupFlatReq_T
#define L2L2_OFFLINE_SETUP_RES          2130            // MathModel        ->	PWS                 Offline setup                           L2L2_OfflineSetupRes_T
#define L2L2_SETUP_RECALC_REQ           2135            // PWS              ->	MathModel           Online setup recalc request             L2L2_SetupRecalcReq_T
#define L2L2_SETUP_RECALC_RES           2140            // MathModel        ->	PWS                 Online setup recalc response            L2L2_SetupRecalcRes_T
#define L2L2_SETUP_ACK                  2145            // MathModel        ->	Report              Setup acknowledgment                    L2L2_SetupAck_T

#define L2L2_ALLOY_DATA_REQ             2146            // MathModel	    ->	DataSend            Alloy Data request                      L2L2_AlloyDataReq_T

#define L2L2_OFFLINE_SETUP_REQ_TM       2121            // PWS              ->	MathModelTM         Offline setup request                   L2L2_OfflineSetupReq_T
#define L2L2_OFFLINE_SETUP_RES_TM       2131            // MathModelTM      ->	PWS                 Offline setup                           L2L2_OfflineSetupRes_T

#define L2L2_QUALITY_CALC_REQ           2149            // Report           ->  StatData            Quality calculation request             L2L2_QualityCalc_T
#define L2L2_QUALITY_RECALC_REQ         2150            // PWS              ->	StatData            Quality recalculation request           L2L2_QualityRecalc_T
#define L2L2_QUALITY_RECALC_RES         2160            // StatData         ->	PWS                 Quality recalculation done              L2L2_QualityRecalcRes_T
#define L2L2_RTH_RESET                  2170            // PWS              ->	RTCM                Roll Thermal Crown model reset          L2L2_RTCReset_T
#define	L2L2_STRETCH_CURVES_REQ         2180            // PWS              ->	ProcessMonitoring   Requires to identify stretch curves     L2L2_StretchCurvesReq_T
#define L2L2_STRETCH_CURVES_RES         2190            // ProcessMonitoring ->	 PWS                Stretch curves identification done      L2L2_StretchCurvesRes_T
//#define L2L2_OIL_CHANGE                 2200            // PWS               ->  ProcessMonitoring  Oil change notification                 L2L2_OilChange_T
//#define L2L2_YS_POLYCURVE_REQ           2210            // PWS               ->  ProcessMonitoring  Request of computing the YS curve       L2L2_YSCoeffReq_T
//#define L2L2_YS_POLYCURVE_RES           2220            // ProcessMonitoring ->  PWS                YS Curve computation executed           L2L2_YSCoeff_T

#define L2L2_TABLE_SETUP_REQ            2230            // PWS              ->  DataSend            Table setup request                     L2L2_TableSetupReq_T
#define L2L2_TABLE_SETUP_ACK            2240            // DataSend         ->  PWS                 Table setup acknowledge                 L2L2_TableSetupAck_T

//#define L2L2_REDUCTION_CALC_REQ         2250            // PWS              ->  MathModel           Calc. req. of a reduction pattern       L2L2_RedPatternReq_T
//#define L2L2_REDUCTION_CALC_RES         2260            // MathModel        ->  PWS                 Calc. result of a reduction pattern     L2L2_RedPatternRes_T

#define	L2L2_EVN_STATUS                 2300            // SampleData       ->	Report              EvnStatus (generic)                     L2L2_EvnStatus_T
#define L2L2_DYN_STATUS                 2310            // SampleData       ->	Report              Device(s) status                        L2L2_DynStatus_T
#define	L2L2_EVN_LOG                    2320            // SampleData       ->	Report              EvnLog (generic)                        L2L2_EvnLog_T

#define L2L2_BUILD_ID_REQUEST           2431            // PWS              ->  Report              Piece ID generation request following customer naming rule L2L2_BuildIdReq_T
#define L2L2_BUILD_ID_RESULT            2432            // Report           ->  PWS                 Piece ID generation result                                 L2L2_BuildIdRes_T

// BAR CODE READER
#define L2L2_COIL_DATA_REQ              2480
#define L2L2_COIL_DATA_EVN              2490
#define L2L2_BARCODE_EVN                2500
#define L2L2_BARCODE_RESET              2510

// SADDLES MANAGEMENT
#define L2L2_MOVE_COIL                  2600            // PWS              ->	Report              Request to change coil saddle			L2L2_MoveCoil_T

#define L2L2_STAT_DATA_READY            8520            // copied from QCS_lib.h

#define L2L2_USED_INPUT_COIL            3040
#define	L2L2_ENTRY_SADDLES_CHANGE       3050            // Entry Saddles Map Change
#define	L2L2_EXIT_SADDLES_CHANGE        3060            // Exit  Saddles Map Change

#define	L2L2_ANONYM_COIL_ID_REQ         3070            // Anonymous Coil ID request
#define	L2L2_ANONYM_COIL_ID_RES         3080            // Anonymous Coil ID response
#define	L2L2_PLANT_DATA_CHANGED         3090            // Plant Data Changed

#define L2L2_L3BUFFER                   2301

#define L2L2_DYNAMIC_DATA               2650            // SampleData       ->  PWS                 Plant Overview page                     L2L2_DynamicData_T
#define L2L2_AK_TREND_BUFFER_REAR       5555            // TrendMng, 3D integration
#define L2L2_AK_TREND_BUFFER_FRONT      5556            // TrendMng, 3D integration
#define L2L2_MILL_TREND_BUFFER          5555            // TrendMng, 3D integration

#define L2L2_RTC_SIM_DATA_REQ           2172    // Simulation Input Data Request  from RTCDynSim to RTCSampler
#define L2L2_RTC_SIM_DATA_RES           2173    // Simulation Input Data Response from RTCSampler to RTCDynSim
#define L2L2_RTC_SIM_DATA_RES_GHOST     2174    // Simulation Input Data Response from RTCSampler to RTCDynSimGhost

#define MAX_USED_SAMPLES                50              // TrendMng, 3D integration
#define MAX_NUM_SIGNALS                 33              // TrendMng, 3D integration // was 21 d.c. 27/01/2015

// struct L2L2_CoilReport_T
#define REP_MAX_DATA_SIZE               131072          // [Bytes] max size of piece report data structure (== 128 kB)

// Constants
// -----------------------------------------------------------------------------
#define NUM_RTCM_SEGMENTS               51          // Number of Roll Thermal Crown barrel segments

#define CFromTable                      0           // Setup mode from table
#define CFromModel                      1           // Setup mode from model

// struct L2L2_CoilReport_T
#define SpacedSamplesMax                100         // Number of spaced samples into Coil Report message

#define CFirstSampleBatch               0           // Generic Coil Report message
#define CLastSampleBatch                10          // Last Coil Report message
#define CScrapSampleBatch               20          // Scrap Coil Report message

// L2L2_SlowDown_T
#define	SLOW_DOWN_TYPE_FULL             1           // Full-Speed Slow Down message
#define	SLOW_DOWN_TYPE_LOW              2           // Low-Speed Slow Down message

// struct L2L2_EvnStatus_T
#define MAX_EVENT_STATUS_ITEMS          100         // Max number of event status items

// struct L2L2_StatusDevice_T
#define MAX_NUM_STATUS_DEVICES          10          // Max number of status devices

// struct L2L2_StatusVariable_T
#define MAX_NUM_STATUS_VARIABLES        100         // Max number of status variables

// struct L2L2_DynStatus_T
#define MAX_NUM_STATUS_VALUES           100         // Max number of values

// struct L2L2_EvnLog_T
#define MAX_NUM_MESSAGES                100         // Max number of log messages

// L2L2_OFFLINE_SETUP_REQ
#define	WORKING_MODE_UNDEFINED          0           // Working Mode Default/Undefined
#define	WORKING_MODE_ROLLING            1           // Working Mode Rolling
#define	WORKING_MODE_SKINPASS           2           // Working Mode Skinpass
#define	WORKING_MODE_RECOILING          3           // Working Mode Recoiling

// Enumerators
// -----------------------------------------------------------------------------
enum RollingMode_T
{
    RollingModeBright                   = 0,            // Last stand rolling mode bright (default)
    RollingModeShotblast                = 1             // Last stand rolling mode shotblast
};

enum OptimMethod_T
{
    TANOptDisabled                      = 0,            // Optimisation disabled
    TANOptLimitsCheckOnly               = 1,            // Pattern reduction can be modified to satisfy plant constraints
    TANOptUnifPowerForEachPass          = 2,            // Pattern reduction can be modified to satisfy plant constraints and achieve uniform power for each pass
    TANOptUnifForceForEachPass          = 3,            // Pattern reduction can be modified to satisfy plant constraints and achieve uniform force for each pass
    TANOptUnifPowerForEachStep_S_BL     = 4,            // Pattern reduction can be modified to satisfy plant constraints and achieve uniform power for each rolling step with exception of first and last
    TANOptUnifForceForEachStep_S_BL     = 5             // Pattern reduction can be modified to satisfy plant constraints and achieve uniform force for each rolling step with exception of first and last
};

enum ThreadingMode_T
{
    ThreadingRequired                   = 1,            // Threading required
    ThreadingNotRequired                = 2             // Threading not required
};

enum AGCMode_T
{
    AGCRolling                          = 0,            // AGC Rolling Mode
    AGCSurfacePass                      = 1,            // AGC Surface Pass Mode
    AGCSkinpass                         = 2             // AGC Skinpass Mode
};

enum TemperMode_T
{
    TemperModeDry                       = 0,            // Temper Mode Dry
    TemperModeWet                       = 1             // Temper Mode Wet
};

// Types
// -----------------------------------------------------------------------------
typedef char T_alpha[sizeof(ALPHA)];
typedef char T_shortstring[sizeof(SHORTSTRING)];
typedef char T_longstring[sizeof(LONGSTRING)];

// Data Structures
// -----------------------------------------------------------------------------
struct SDFeedbackStatData_T                             // Every field is an array of AVG/MIN/MAX/SDD values
{
    float MILL_SPEED[4];                                // Mill Speed
    float UN_RE_WINDER_SPEED[4];                        // Un/Re-Coiler Speed - [mpm] (used for the first stand (unwinder) or for the last stand (rewinder))
    float EN_THK[4];                                    // Entry Thickness - [mm]
    float EX_THK[4];                                    // Exit Thickness - [mm]
    float EX_THK_1[4];                                  // Exit Thickness 1 - [mm]
    float EX_THK_2[4];                                  // Exit Thickness 2 - [mm]
    float EX_GM_THK[4]; //TODO: TO CHECK!!!!!!
    float EX_WDT[4];                                    // Exit Width - [mm]
    float TRG_THK[4];                                   // Target Thickness - [mm]
    float GAP[4];                                       // Gap - [mm]
    float FORCE[4];                                     // Force - [kN]
    float DIFF_FORCE[4];                                // Differential Force - [kN]
    float EN_TENS[4];                                   // Entry Tension - [MPa]
    float DIFF_EN_TENS[4];                              // Differential Entry Tension - [MPa]
    float EX_TENS[4];                                   // Exit Tension - [MPa]
    float DIFF_EX_TENS[4];                              // Differential Exit Tension - [MPa]
    float EN_STRIP_SPEED[4];                            // Entry Strip Speed - [mpm]
    float EX_STRIP_SPEED[4];                            // Exit Strip Speed - [mpm]

    float MOTOR_TORQUE[4];                              // Motor Torque - [Nm]
    float UN_RE_TORQUE[4];                              // Un/Re-Coiler Torque - [Nm] (used for the first stand (unwinder) or for the last stand (rewinder))
    float MOTOR_POWER[4];                               // Main Motor Power - [kW]
    float UN_RE_POWER[4];                               // Un/Re-Coiler Power - [kW] (used for the first stand (unwinder) or for the last stand (rewinder))
    float MOTOR_CURRENT[4];                             // Main Motor Current - [A]
    float UN_RE_CURRENT[4];                             // Un/Re-Coiler Current - [A] (used for the first stand (unwinder) or for the last stand (rewinder))

    float FSLIP[4];                                     // Forward Slip - [-]

    float WRB[4];                                       // Work Roll Bending - [kN]
    float IRB[4];                                       // Intermediate Roll Bending - [kN]
    float DWRB[4];                                      // Differential Work Roll Bending TOP/DS-NDS [kN]
    float DIRB[4];                                      // Differential Intermediate Roll Bending TOP/DS-NDS [kN]
    float WRS[4];                                       // Work Roll Shifting - [mm]
    float IRS[4];                                       // Intermediate Roll Shifting - [mm]
    float TILT[4];                                      // Tilting - [mm]

    float TRG_SHAPE_BOW[4];                             // Target Shape BOW - [I-Units]
    float TRG_SHAPE_QB[4];                              // Target Shape QB - [I-Units]
    float I_SHAPE_ERR[4];                               // Identified Shape Error - [I-Units]
    float I_SHAPE_SDD[4];                               // Used only for last stand [I-Units]
    float I_SHAPE_REV[4];                               // Used only for last stand [I-Units] (specific for Bohler CRM)
    float I_SHAPE_TILT[4];                              // Identified Shape TILTING - [I-Units]
    float I_SHAPE_BOW[4];                               // Identified Shape BOW - [I-Units]
    float I_SHAPE_QB[4];                                // Identified Shape QB - [I-Units]

    float SPRAY_SUPP_TEMP[4];                           // Spray supply temperature - [°C]
    float SPRAY_SUPP_PRES[4];                           // Spray supply pressure - [bar]
    float SPRAY_SUPP_FLOW[4];                           // Spray supply mass flow - [l/min]
    float LUBRIC_OIL_FLOW[4];

    float EN_STRIP_TEMP[4];                             // Entry Strip temperature - [°C]
    float EX_STRIP_TEMP[4];                             // Exit  Strip temperature - [°C]

    float STRIP_WIDTH[4];                               // Used only for last stand
    float STRIP_CENTERLINE_POS[4];                      // Used only for last stand
    float PAPER_TENS[4];                                // Used only for last stand
    float ELONGATION[4];                                // Elongation - [%]

    int MEAS_EN_THK_OK;                                 // Measuring Device Flag for Entry Thickness - [-]
    int MEAS_EX_THK_OK;                                 // Measuring Device Flag for Exit Thickness - [-]
    int MEAS_EN_SPD_OK;                                 // Measuring Device Flag for Entry Speed - [-]
    int MEAS_EX_SPD_OK;                                 // Measuring Device Flag for Exit Speed - [-]
    int MEAS_SHAPEMETER_OK;                             // Measuring Device Flag for Shapemeter - [-]
    int MEAS_EN_TEMP_OK;                                // Measuring Device Flag Entry Pyrometer - [-]
    int MEAS_EX_TEMP_OK;                                // Measuring Device Flag Exit Pyrometer - [-]

    int MEAS_OUT_THK_1_OK;                              // Measurement on mill output Thickness 1 ok
    int MEAS_OUT_THK_2_OK;                              // Measurement on mill output Thickness 2 ok

    float PROFILE_THK_DS[4];
    float PROFILE_THK_CL[4];
    float PROFILE_THK_OS[4];
    //float HEAD_DIST_DS[4];
    //float HEAD_DIST_OS[4];

	int MEAS_PROFILE_OK;

    int NUM_SAMPLES;                                    // Total number of samples used to build the statistical data	[-]
};

struct SDStandFeedbackStatData_T  
{
    int STAND_NO;                                       // Stand number

    float SHAPE_POS[NUM_USED_SHAPE];                    // Shape reference positions - [mm]
    float SHAPE_MPA[NUM_USED_SHAPE];                    // Shape feedback - [MPa]
    float SHAPE_IU[NUM_USED_SHAPE];                     // Shape feedback - [I-Units]
    float SHAPE_TRG_IU[NUM_USED_SHAPE];                 // Shape target - [I-Units]

//  float MPA_SHAPE[NUM_USED_SHAPE];                    // Measured shape - [MPa] (if available)
//  float MPA_SHAPE_TRG[NUM_USED_SHAPE];                // Target Shape - [MPa] (if available)

    float TAIL_TILT;                                    // Tail Tilting [mm]
    float HEAD_DIST_DS;                                 // Head Distance DS [mm]
    float HEAD_DIST_OS;                                 // Head Distance OS [mm]

    float VALVE_STATUS[RTC_NUM_SELECT_NOZZLES];         // Selective Cooling valve status - [%]
    struct SDFeedbackStatData_T SDFeedbackStatData;     // Feedback Statistical Data
};

struct SpacedSamples_T
{
	int SEQ_SAMPLE_NUM[SpacedSamplesMax];				// Sequential sample number concerning the same coil

	float SAMPLE_OFFSET[SpacedSamplesMax];				// Offset from the head of the coil - [mm]
	float SAMPLE_EN_OFFSET[SpacedSamplesMax];			// Offset from the head of the piece referred to entry side - [m] // d.c. 15-12-2015

	float MILL_SPEED[SpacedSamplesMax];					// Mill Speed - [mpm]
	float UN_RE_SPEED[SpacedSamplesMax];				// Recoiling Speed - [mpm]
	float EN_THK[SpacedSamplesMax];						// Entry Thickness - [mm]
	float EX_THK[SpacedSamplesMax];						// Exit Thickness - [mm]
	float EX_WDT[SpacedSamplesMax];			// NEW		// Exit Width - [mm]
	float TRG_THK[SpacedSamplesMax];					// Target thickness - [mm]
	float GAP[SpacedSamplesMax];						// Roll Gap Center Position - [kN]
	float FORCE[SpacedSamplesMax];						// Total Rolling Force - [kN]
	float DIFF_FORCE[SpacedSamplesMax];					// Differential (DS-NDS) Total Rolling Force - [kN]
	float EN_TENS[SpacedSamplesMax];					// Entry Tension - [MPa]
	float DIFF_EN_TENS[SpacedSamplesMax];				// Differential (DS-NDS) Entry Tension - [MPa]
	float EX_TENS[SpacedSamplesMax];					// Exit Tension - [MPa]
	float DIFF_EX_TENS[SpacedSamplesMax];				// Differential (DS-NDS) Exit Tension - [mpm]
	float EN_STRIP_SPEED[SpacedSamplesMax];				// Strip Entry Speed - [mpm]
	float EX_STRIP_SPEED[SpacedSamplesMax];				// Strip Exit Speed - [N]

	float MOTOR_TORQUE[SpacedSamplesMax];				// Motor Torque - [Nm]
	float UN_RE_TORQUE[SpacedSamplesMax];				// Recoiling Torque - [Nm]
	float MOTOR_POWER[SpacedSamplesMax];				// Motor Power - [kW]
	float UN_RE_POWER[SpacedSamplesMax];				// Recoiling Power - [kW]
	float MOTOR_CURRENT[SpacedSamplesMax];				// Motor Current - [A]
	float UN_RE_MOTOR_CURRENT[SpacedSamplesMax];		// Recoiling Motor Current - [A]

	float FSLIP[SpacedSamplesMax];						// Forward Slip - [-]

	float WRB[SpacedSamplesMax];						// Work Roll Bending - [N]
	float DWRB[SpacedSamplesMax];						// Differential Work Roll Bending - [N] (NEW)
	float IRB[SpacedSamplesMax];						// Intermediate Roll Bending - [N]
	float DIRB[SpacedSamplesMax];						// Differential Intermediate Roll Bending TOP/DS-NDS - [N]
	float WRS[SpacedSamplesMax];						// Work Roll Shifting - [mm]
	float IRS[SpacedSamplesMax];						// Intermediate Roll Shifting - [mm]
	float TILTING[SpacedSamplesMax];					// Tilting - [mm]

	float TRG_SHAPE_BOW[SpacedSamplesMax];				// Target Shape Bow - [I-Units]
	float TRG_SHAPE_QB[SpacedSamplesMax];				// Target Shape Quarter Buckle - [I-Units]
	float I_SHAPE_ERR[SpacedSamplesMax];				// Shape error measurement from shapemeter - [I-Units]
	float I_SHAPE_SDD[SpacedSamplesMax];				// Shape error standard deviation from shapemeter - [I-Units]
	float I_SHAPE_REV[SpacedSamplesMax];				// Shape error maximum per shapemeter revolution (specific for Bohler CRM) - [I-Units]
	float I_SHAPE_TILT[SpacedSamplesMax];				// Shape TILTING identified from shapemeter - [I-Units]
	float I_SHAPE_BOW[SpacedSamplesMax];				// Shape BOW identified from shapemeter - [I-Units]
	float I_SHAPE_QB[SpacedSamplesMax];					// Shape QB identified from shapemeter - [I-Units]

	float SPRAY_SUPP_FLOW[SpacedSamplesMax];			// Roll Coolant Water Mass Flow (in rolling direction) - [l/min]
	float SPRAY_SUPP_TEMP[SpacedSamplesMax];			// Roll Coolant Water Temperature (in rolling direction) - [°C]
	float SPRAY_SUPP_PRES[SpacedSamplesMax];			// Roll Coolant Water Pressure (in rolling direction) - [bar]
	float LUBRIC_OIL_FLOW[SpacedSamplesMax];			// Lubrication Oil Mass Flow (in rolling direction) - [l/min]

	float EN_STRIP_TEMP[SpacedSamplesMax];				// Entry measured strip temperature - [°C]
	float EX_STRIP_TEMP[SpacedSamplesMax];				// Exit measured strip temperature - [°C]

	float STRIP_WIDTH[SpacedSamplesMax];				// Strip width measured by shapemeter - [mm]
	float STRIP_CENTERLINE_POS[SpacedSamplesMax];		// Strip offest from centerline measured by shapemeter (< 0 = DS; > 0 = OS) - [mm]
	float PAPER_TENS[SpacedSamplesMax];					// Paper tension (0 if no paper) - [N]
	float ELONGATION[SpacedSamplesMax];		// NEW		// Elongation - [%]

	float MILL_STS[SpacedSamplesMax];					// Mill Status Bitmask
	float AGC_STS[SpacedSamplesMax];   					// 0= AGC Off, 1= AGC On
	float AFC_STS[SpacedSamplesMax];   					// 0= AFC Off, 1= AFC On
	float MEAS_EN_THK_OK[SpacedSamplesMax];				// Measurement on en thk ok
	float MEAS_EX_THK_OK[SpacedSamplesMax];				// Measurement on ex thk ok
	float MEAS_EN_SPD_OK[SpacedSamplesMax];				// Measurement on en spd ok
	float MEAS_EX_SPD_OK[SpacedSamplesMax];				// Measurement on ex spd ok
	float MEAS_SHAPEMETER_OK[SpacedSamplesMax];			// Measurement on shape ok
	float MEAS_EN_TEMP_OK[SpacedSamplesMax];			// NEW - Measurement on entry strip temperature ok
	float MEAS_EX_TEMP_OK[SpacedSamplesMax];			// NEW - Measurement on exit strip temperature ok

    float MEAS_PROFILE_OK[SpacedSamplesMax];            // Measurement on profile gauge ok

    float PROFILE_THK_DS[SpacedSamplesMax];             // DS Thickness     [mm]
    float PROFILE_THK_CL[SpacedSamplesMax];             // CL Thickness     [mm]
    float PROFILE_THK_OS[SpacedSamplesMax];             // OS Thickness     [mm]
    float HEAD_DIST_DS[SpacedSamplesMax];               // DS Head distance [mm]
    float HEAD_DIST_OS[SpacedSamplesMax];               // OS Head distance [mm]

    float CROWN_IMS[SpacedSamplesMax];                  // Crown measured by IMS (C40, signed) - [mm]
    float WEDGE_IMS[SpacedSamplesMax];                  // Wedge measured by IMS (W40, signed) - [mm]

	float ACCELERATION[SpacedSamplesMax];   			// Acceleration Flag

	float SHAPE_MPA[SpacedSamplesMax][NUM_USED_SHAPE];
	float TRG_SHAPE_MPA[SpacedSamplesMax][NUM_USED_SHAPE];

	float SHAPE_IU[SpacedSamplesMax][NUM_USED_SHAPE];
	float TRG_SHAPE_IU[SpacedSamplesMax][NUM_USED_SHAPE];

	float VALVE_STATUS[SpacedSamplesMax][NUM_USED_SHAPE]; //d.c. 03-12-2015
};

struct EntrySpacedSamples_T
{
    int SEQ_SAMPLE_NUM[SpacedSamplesMax];               // Sequential sample number concerning the same coil

    float SAMPLE_OFFSET[SpacedSamplesMax];              // Offset from the head of the coil - [m]
    float MILL_SPEED[SpacedSamplesMax];                 // Mill Speed - [mpm]
    float EN_THK[SpacedSamplesMax];                     // Entry Thickness - [mm]
    int AGC_STS[SpacedSamplesMax];                      // AGC Status (0=ON, 1=OFF)
    float ACCELERATION[SpacedSamplesMax];               // Acceleration status for quality calculation (0=mill in steady-state, 1=mill in acceleration/deceleration)

    float SHAPE_MPA[SpacedSamplesMax][NUM_USED_SHAPE];
//  float SHAPE_IU[SpacedSamplesMax][NUM_USED_SHAPE];
    float TRG_SHAPE_MPA[SpacedSamplesMax][NUM_USED_SHAPE];
};

struct EntryCoilRepData_T
{
    int EN_COIL_NO;
    T_alpha EN_COIL_ID;
//  char EN_COIL_ID[COIL_ID_SZ];                        // Entry Coil ID
    int NUM_SAMPLES;                                    // Number of samples contained in the message
    int SAMPLE_BATCH_TYPE;                              // Sample batch type
                                                        //  - 0 for the 1st batch of samples for that coil
                                                        //  - 10 for the last batch of samples for that coil

    struct EntrySpacedSamples_T SpacedSampleData;
};

struct PDI_T
{
    int DISABLED_STAND;                                 // Disabled stand bitmask (1 = Disabled, 0 = Enabled) - [-]

    T_alpha MATERIAL_GRADE_ID;                          // Material Grade ID - [-]
    int SOURCE_CODE_ID;                                 // Source Process Code ID - [-]
    int DEST_CODE_ID;                                   // Destination Process Code ID - [-]

    float THICKNESS;                                    // Entry Thickness - [mm]
    float LAST_ANN_THK;                                 // Last Annealing Thickness - [mm]
    float WIDTH;                                        // Entry Width - [mm]
    float WEIGHT;                                       // Entry Weight - [kg]
    float LENGTH;                                       // Entry Length - [m]
    float EXTERNAL_DIAMETER;                            // Outer Diameter - [mm]
    float INTERNAL_DIAMETER;                            // Inner Diameter - [mm]
    float ENTRY_CROWN;                                  // Entry Coil Crown - [µm]
    float MAX_ENTRY_TENS_FIRST;                         // First Pass Max Entry Tension.  If not specified (i.e. if 0) it is taken from process rules. - [kN]
    float ENTRY_TEMP;                                   // Entry Temperature - [°C]
    float ENTRY_BOW;                                    // Entry BOW - [I-Units]
    float ENTRY_QB;                                     // Entry QB - [I-Units]
    int ENTRY_PAPER;                                    // Entry Paper Flag - [-]
    float PAPER_THICKNESS;                              // Entry Paper Thickness - [mm]
    float PAPER_WIDTH;                                  // Entry Paper Width - [mm]
    float PAPER_TENSION;                                // Entry Paper Tension - [N]
    float ENTRY_YS;                         // NEW      // Entry Yield Stress - [MPa] (Hot Skinpass / Temper Mill only)

    float TARGET_THICKNESS;                             // Target Thicknesss - [mm]
    float TARGET_THICKNESS_PTOL;                        // Target Thickness Positive Tol. If not specified (i.e. if 0) it is taken from process rules. - [mm]
    float TARGET_THICKNESS_NTOL;                        // Target Thickness Negative Tol. If not specified (i.e. if 0) it is taken from process rules. - [mm]
    float TARGET_SHAPE_BOW;                             // Target Shape BOW - [I-Units]
    float TARGET_SHAPE_QB;                              // Target Shape QB - [I-Units]
    float TARGET_SHAPE_TOL;                             // Target Shape Tolerance - [I-Units]
    float TARGET_INTERNAL_DIAMETER;                     // Target Inner Diameter - [mm]
    float TARGET_EXIT_TENS;                             // Target Exit Tension - [kN]
    float TARGET_TEMP;                                  // Target Temperature - [°C]
    int TARGET_PAPER;                                   // Target Paper Flag - [-]
    float TARGET_PAPER_THICKNESS;                       // Target Paper Thickness - [mm]	//ZZ 110219
    float TARGET_PAPER_WIDTH;                           // Target Paper Width - [mm]		//ZZ 110219
    float TARGET_PAPER_TENSION;                         // Target Paper Tension - [N]		//ZZ 110219

    int PATTERN_NO;                                     // Standard Reduction Pattern - [-]
    int SADDLE_NO;                                      // Saddle No (entry reel for CHUNLEI) - [-]
    int WORKING_MODE;                                   // Working Mode - [-]
};

struct MaterialData_T
{
    T_alpha MATERIAL_GRADE_ID;                          // Material Grade ID
    int GRADE_GROUP_ID;                                 // Grade Group ID

    int ALLOY_CODE;                                     // Alloy Code
    T_alpha ALLOY_DESCRIPTION;                          // Alloy Description

    float YIELD_STRESS;                                 // Yield Stress - [MPa]
    float DENSITY;                                      // Density - [kg/m3]
};

struct ProcRuleFlatness_T
{
    float EDGE_DROP_COEFF;                              // Edge drop coefficient - [-]
    float TRG_SHAPE_QB_FRS;                             // Target Shape BOW for the First Rolling Step - [I-Units]
    float TRG_SHAPE_BOW_FRS;                            // Target Shape QB for the First Rolling Step - [I-Units]
    float TRG_SHAPE_BOW;                                // Target Shape BOW for the Generic Rolling Step - [I-Units]
    float TRG_SHAPE_QB;                                 // Target Shape QB for the Generic Rolling Step - [I-Units]

    float TRG_SHAPE_BOW_THD;                            // Trg Shape Bow Coeff for the first rolling step in threading mode - [I-Units]	
    float CROWN_TO_TRG_SHAPE_BOW;                       // Crown to Trg Shape Bow conversion gain - [I-Units/um]

    float T_W1_FRS;                                     // Trim on wedge no. 1 for the First Rolling Step - [mm]
    float T_W2_FRS;                                     // Trim on wedge no. 2 for the First Rolling Step - [mm]
    float T_W3_FRS;                                     // Trim on wedge no. 3 for the First Rolling Step - [mm]
    float T_W4_FRS;                                     // Trim on wedge no. 4 for the First Rolling Step - [mm]
    float T_W5_FRS;                                     // Trim on wedge no. 5 for the First Rolling Step - [mm]

    float T_W1;                                         // Trim on wedge no. 1 for the Generic Rolling Step - [mm]
    float T_W2;                                         // Trim on wedge no. 2 for the Generic Rolling Step - [mm]
    float T_W3;                                         // Trim on wedge no. 3 for the Generic Rolling Step - [mm]
    float T_W4;                                         // Trim on wedge no. 4 for the Generic Rolling Step - [mm]
    float T_W5;                                         // Trim on wedge no. 5 for the Generic Rolling Step - [mm]
};

struct ProcRuleDelFlatness_T
{
	float TRG_SHAPE_BOW_LRS;							// Target Shape BOW for the Last Rolling Step - [I-Units]
	float TRG_SHAPE_QB_LRS;								// Target Shape QB for the Last Rolling Step - [I-Units]
	float TRG_SHAPE_BOW_BLRS;							// Target Shape BOW for the Before Last Rolling Step - [I-Units]
	float TRG_SHAPE_QB_BLRS;							// Target Shape QB for the Before Last Rolling Step - [I-Units]

	float T_W1_LRS;										// Trim on wedge no. 1 for the Last Rolling Step - [mm]
	float T_W2_LRS;										// Trim on wedge no. 2 for the Last Rolling Step - [mm]
	float T_W3_LRS;										// Trim on wedge no. 3 for the Last Rolling Step - [mm]
	float T_W4_LRS;										// Trim on wedge no. 4 for the Last Rolling Step - [mm]
	float T_W5_LRS;										// Trim on wedge no. 5 for the Last Rolling Step - [mm]

	float T_W1_BLRS;									// Trim on wedge no. 1 for the Before Last Rolling Step - [mm]
	float T_W2_BLRS;									// Trim on wedge no. 2 for the Before Last Rolling Step - [mm]
	float T_W3_BLRS;									// Trim on wedge no. 3 for the Before Last Rolling Step - [mm]
	float T_W4_BLRS;									// Trim on wedge no. 4 for the Before Last Rolling Step - [mm]
	float T_W5_BLRS;									// Trim on wedge no. 5 for the Before Last Rolling Step - [mm]
};

struct ProcRuleAGC_T
{
	float TRG_THK_PTOL_SETUP;							// Target Thickness Positive Tolerance Setup - [mm]
	float TRG_THK_NTOL_SETUP;							// Target Thickness Negative Tolerance Setup - [mm]
	float TRG_THK_PTOL_L1SS;							// Target Thickness Positive Tolerance L1-Steady-State - [mm]
	float TRG_THK_NTOL_L1SS;							// Target Thickness Negative Tolerance L1-Steady-State - [mm]
	float TRG_THK_PTOL_L2SS;							// Target Thickness Positive Tolerance L2-Steady-State - [mm]
	float TRG_THK_NTOL_L2SS;							// Target Thickness Negative Tolerance L2-Steady-State - [mm]
	float TRG_THK_PTOL_L1T;								// Target Thickness Positive Tolerance L1-Transient - [mm]
	float TRG_THK_NTOL_L1T;								// Target Thickness Negative Tolerance L1-Transient - [mm]
	float TRG_THK_PTOL_L2T;								// Target Thickness Positive Tolerance L2-Transient - [mm]
	float TRG_THK_NTOL_L2T;								// Target Thickness Negative Tolerance L2-Transient - [mm]
};

struct ProcRuleAFC_T
{
	float TRG_SHP_TOL_L1SS;								// Target Shape Tolerance L1-Steady-State - [I-Units]
	float TRG_SHP_TOL_L2SS;								// Target Shape Tolerance L2-Steady-State - [I-Units]
	float TRG_SHP_TOL_L1T;								// Target Shape Tolerance L1-Transient - [I-Units]
	float TRG_SHP_TOL_L2T;								// Target Shape Tolerance L2-Transient - [I-Units]
};

struct ProcRuleRedSpd_T
{
	float MIN_REDUCTION;								// Min Reduction - [%]
	float MAX_REDUCTION;								// Max Reduction - [%]
	float MAX_REDUCTION_ABS;							// Max Absolute Reduction - [mm]

	float MAX_RED_FRS;									// Max Reduction for the First Rolling Step - [%]
	float MAX_RED_ABS_FRS;								// Max Absolute Reduction for the First Rolling Step - [mm]
	float MAX_RED_BLRS_COLD;							// Max Reduction for the Before Last Rolling Step - cold case - [%]
	float MAX_RED_ABS_BLRS_COLD;						// Max Absolute Reduction for the Before Last Rolling Step - cold case - [mm]
	float MAX_RED_LRS_COLD;								// Max Reduction for the Last Rolling Step - cold case - [%]
	float MAX_RED_ABS_LRS_COLD;							// Max Absolute Reduction for the Last Rolling Step - cold case - [mm]
	float MAX_RED_BLRS_HOT;								// Max Reduction for the pass Before Last Rolling Step - hot case - [%]
	float MAX_RED_ABS_BLRS_HOT;							// Max Absolute Reduction for the Before Last Rolling Step - hot case - [mm]
	float MAX_RED_LRS_HOT;								// Max Reduction for the Last Rolling Step - hot case - [%]
	float MAX_RED_ABS_LRS_HOT;							// Max Absolute Reduction for the Last Rolling Step - hot case - [mm]

	float TEMP_THRESHOLD_HOT;							// Temperature threshold for hot mill process rules	- [°C]

	float MAX_STRIP_SPD;								// Max Mill Speed - [mpm]
	float MAX_STRIP_SPD_FP;								// Max Mill Speed for the First Pass - [mpm]
	float MAX_STRIP_SPD_BLP;							// Max Mill Speed for the Before Last Pass - [mpm]
	float MAX_STRIP_SPD_LP;								// Max Mill Speed for the Last Pass - [mpm]

	float THREAD_TRG_RED;								// Threading target reduction - [%]
	float TAIL_OUT_FORCE_RED;							// Tail-out force reduction - [%]
	float THREAD_THR_LEN1;								// Threading threshold length 1 - [m]
	float THREAD_THR_LEN2;								// Threading threshold length 2 - [m]
	float EXIT_STRIP_THD_SPEED_PERC;					// Exit Strip Speed Threading Speed percentage - [%]
	float EXIT_STRIP_LOW_SPEED_PERC;					// Exit Strip Speed Low Speed percentage - [%]

	int OP_MODE_FP_EN;									// Entry/Uncoiling Operation Mode for the First Pass - [-]
	int OP_MODE_GP_EN;									// Entry/Uncoiling Operation Mode for the Generic Pass - [-]
	int OP_MODE_BLP_EN;									// Entry/Uncoiling Operation Mode for the Before Last Pass - [-]
	int OP_MODE_LP_EN;									// Entry/Uncoiling Operation Mode for the Last Pass - [-]
	int OP_MODE_FP_EX;									// Exit/Recoiling Operation Mode for the First Pass - [-]
	int OP_MODE_GP_EX;									// Exit/Recoiling Operation Mode for the Generic Pass - [-]
	int OP_MODE_BLP_EX;									// Exit/Recoiling Operation Mode for the Before Last Pass - [-]
	int OP_MODE_LP_EX;									// Exit/Recoiling Operation Mode for the Last Pass - [-]

	float MAX_THK_TENCTRL;								// Max Thickness for Tension Control - [um]

	float MAX_COIL_TEMP;								// Max coil temperature	- [°C]
	float MAX_COIL_TEMP_LP;								// Max coil temperature	last pass - [°C]
};

struct ProcRuleReduction_T
{
    float RED_STAND_1;                                  // Reduction Stand #1 - [p.u.]
    float RED_STAND_2;                                  // Reduction Stand #2 - [p.u.]
    float RED_STAND_3;                                  // Reduction Stand #3 - [p.u.]
    float RED_STAND_4;                                  // Reduction Stand #4 - [p.u.]
    float RED_STAND_5;                                  // Reduction Stand #5 - [p.u.]
    float FORCE_SHOTBLAST_MIN;                          // Min Shotblast Force - [kN]
    float FORCE_SHOTBLAST_MAX;                          // Max Shotblast Force - [kN]
};

struct ProcRuleForce_T
{
    float MIN_FORCE;                                    // Min Force - [kN]
    float MAX_FORCE;                                    // Max Force - [kN]
};

struct ProcRuleSpecTens_T
{
    float K_EX_TENS;                                    // Tension gain (exit side)
    float K_EX_TENS_LOW;                                // Tension gain at low speed (exit side)
    float H_MAX;                                        // Maximum thickness for tension
    float A_EX;                                         // Exit coefficients for tension
    float B_EX;                                         // Exit coefficients for tension
    float C_EX;                                         // Exit coefficients for tension

    float MIN_RED;                                      // Min Reduction - [%]
    float MAX_RED;                                      // Max Reduction - [%]
    float MIN_TEN;                                      // Min Tension - [MPa]
    float MAX_TEN;                                      // Max Tension - [MPa]
};

struct ProcRuleMatGrade_T
{
    float MAX_EN_TENS;                                  // Min Entry/Uncoiling Tension - [MPa]
    float MIN_EN_TENS;                                  // Max Entry/Uncoiling Tension - [MPa]
    float MAX_EX_TENS;                                  // Min Exit/Recoiling Tension - [MPa]
    float MIN_EX_TENS;                                  // Max Exit/Recoiling Tension - [MPa]

    float MAX_SPEC_FORCE;                               // Max Specific Force - [kN/mm]
    float MAX_FORCE_LRS;                                // Max Rolling Force for the Last Rolling Step - [kN]
    float MIN_FORCE_LRS;                                // Min Rolling Force for the Last Rolling Step - [kN]
};

struct ProcRuleMatTen_T
{
	float K_EN_TENS;									// Tension gain (entry side)
	float K_EN_TENS_LOW;								// Tension gain at low speed (entry side)
	float A_EN;											// Entry coefficients for tension
	float B_EN;											// Entry coefficients for tension
	float C_EN;											// Entry coefficients for tension

//	float K_IN_TENS;									// Tension gain (interstand)
//	float K_IN_TENS_LOW;								// Tension gain at low speed (interstand)
//	float A_IN;											// Exit coefficients for tension
//	float B_IN;											// Exit coefficients for tension
//	float C_IN;											// Exit coefficients for tension

	float K_EX_TENS;									// Tension gain (exit side)
	float K_EX_TENS_LOW;								// Tension gain at low speed (exit side)
	float A_EX;											// Exit coefficients for tension
	float B_EX;											// Exit coefficients for tension
	float C_EX;											// Exit coefficients for tension

	float MAX_EN_TENS;									// Min Entry/Uncoiling Tension - [MPa]
	float MIN_EN_TENS;									// Max Entry/Uncoiling Tension - [MPa]
	float MAX_EX_TENS;									// Min Exit/Recoiling Tension - [MPa]
	float MIN_EX_TENS;									// Max Exit/Recoiling Tension - [MPa]

	float MAX_SPEC_FORCE;								// Max Specific Force - [kN/mm]
};

struct ProcRuleEnTenpractice_T
{
	float MAX_EN_TENS_FP;								// Max Entry Tension First Pass - [kN]
};

struct ProcRuleDelTenpractice_T
{
	float MAX_EX_TENS_LP;								// Max Exit Tension for the Last Pass - [MPa]
	float TAPER_OVER_TENS;								// Taper Overtension - [%]
	float TAPER_EXP_DIAM1;								// Expire Diameter 1st Level - [%]
	float TAPER_EXP_DIAM2;								// Expire Diameter 2nd Level - [%]
};

struct ProcRuleSpeed_T
{
	float THREAD_SPEED;									// Threading Speed - [mpm]
	float LOW_SPEED;									// Low Speed - [mpm]
	float THREAD_TOT_RED;								// Threading Total Reduction - [%]
	float THREAD_LEN_1;									// Threading Length 1 - [m]
	float THREAD_LEN_2;									// Threading Length 2 - [m]
	float TAIL_OUT_FORCE_RED;							// Tailout Force Reduction - [%]
};

struct ProcRuleAncillary_T
{
    // First pass only (setup header data)
    int SROLL_OP_MODE;                                  // S-Roll Operation Mode: 0 = Deflector; 1 = Bridle;
    float ROLL5_INTERMESH_1;                            // 5 rolls flattener: Intermesh #1 - [mm]
    float ROLL5_INTERMESH_2;                            // 5 rolls flattener: Intermesh #2 - [mm]
    float DE_BEND_SHEAR_GAP;                            // De-bend unit shear gap [mm]

    // All passes (setup step data)
    int BELT_WRAPPER_FLAG;                              // Exit Gripper / Belt Wrapper flag - [-]
    float BRIDLE_GAP;                                   // Free Bridle Gap - [mm]
    float FLATTENER_INTERMESH;                          // Flattener Intermesh - [mm]
    float SHEAR_GAP;                                    // Entry Shear Gap [mm]
    float EX_SHEAR_GAP;     // new TON DONG A - 2S CRM  // Exit  Shear Gap [mm]
    int EN_AIR_WIPERS;      // new TON DONG A - 2S CRM  // Entry Air wipers enabled flag [-]
    int EX_AIR_WIPERS;      // new TON DONG A - 2S CRM  // Exit  Air wipers enabled flag [-]
    float HOLD_DOWN_FORCE;  // new TON DONG A - 2S CRM  // Hold down force [%]
};

struct ProcRuleRedPractice_T
{
    int NUM_PASSES;                                     // Number of passes - if NUM_PASSES=0 then this rule is not defined
    float W[MAX_NUM_STEPS];                             // Draft Weights - [p.u.]
};

struct ProcessRules_T
{
	// Process Limits
	struct ProcRuleRedSpd_T RedSpd;						// Reversing only
//	struct ProcRuleSpeed_T Speed;						// Tandem only
	struct ProcRuleMatGrade_T MatGrade;					// Reversing only
	struct ProcRuleEnTenpractice_T EnTenpractice;		// Non continuous only
	struct ProcRuleDelTenpractice_T DelTenpractice;
//	struct ProcRuleForce_T Force[NUM_STANDS];			// Tandem only

	// Standard Practice
	struct ProcRuleSpecTens_T    SpecTens[NUM_STANDS+1];	// Tandem/Double Stand only
	struct ProcRuleRedPractice_T RedPractice;			    // Reduction Practice
//	struct ProcRuleReduction_T   Reduction;				    // Tandem only

	struct ProcRuleFlatness_T    Flatness;
	struct ProcRuleDelFlatness_T DelFlatness;
//	struct ProcRuleAncillary_T   Ancillary;				// Reversing only  //ZZ-6 - NOT USED IN REQUEST

	// Performance Practice
	struct ProcRuleAGC_T AGC;
	struct ProcRuleAFC_T AFC;
};

struct WeightsPattern_T
{
    float PassWeights[MAX_NUM_PASSES];
    float StandWeights[NUM_STANDS][MAX_NUM_PASSES];
};

struct ReductionTable_T
{
    struct WeightsPattern_T Pattern[MAX_NUM_PASSES];
};

struct Trims_T
{
    // NOT USED in reversing mills
    float TR_RED[NUM_STANDS];                           // Trims on Reduction - [%]
    float TR_WR_BEND[NUM_STANDS];                       // Trims on Work Roll Bending - [%]
    float TR_IR_BEND[NUM_STANDS];                       // Trims on Intermediate Roll Bending - [%]
    float TR_IR_SHIFT[NUM_STANDS];                      // Trims on Intermediate Roll Shifting - [%]
    float TR_MAX_EXIT_SPD;                              // Trim on full-speed max exit strip speed - [%]
    float TR_LOW_MAX_EXIT_SPD;                          // Trim on low-speed max exit strip speed - [%]
    float TR_EXIT_TENS[NUM_STANDS+1];                   // Trims on full-speed exit tension - [%]
    float TR_LOW_EXIT_TENS[NUM_STANDS+1];               // Trims on low-speed exit tension - [%]
};

struct PlantStatus_T
{
	// Coming with setup request from Level 1
//	int SHOTBLAST_MODE;									// Shotblast mode
	float SPEED_UP_RATE;								// Speed-up rate - [mpm/s]
	float SLOW_DOWN_RATE;								// Slow-down rate - [mpm/s]
	float MILL_CUT_SPEED_TRG;							// Mill cut speed target - [mpm]

	// Coming with dynamic data from Level 1
	float PREV_LIN_TRG_SPEED;							// Previous line target speed (pickling speed in case of a pickling coupled with tandem) - [mpm]
	float ACCU_EXIT_TENS;								// Accumulator exit tension - [kN]
	float ACCU_STRIP_LEN;								// Accumulator strip length - [m]
	float ACCU_CURR_STS;								// Accumulator status - [%]
};

struct RollStatus_T
{
	float TEMPERATURE;									// Work Roll(s) Temperature in offline setup for Process Rules selection
	float ROUGHNESS;									// Work Roll(s) Actual Roughness - [µm]
	float CROWN;										// Work Roll(s) Mechanical Crown - [µm]

	float WR_TOP_DIAM;                                   // [mm]
    float WR_BOT_DIAM;                                   // [mm]
    float IR_TOP_DIAM;                                   // [mm]
    float IR_BOT_DIAM;                                   // [mm]
    float BUR_TOP_DIAM;                                  // [mm]
    float BUR_BOT_DIAM;                                  // [mm]
};

struct TechConfig_T
{
	int RECOILING_ADMITTED;
	int LAST_ROLLING_STAND;
	int DELIVERY_SIDE;
};

struct EvnStatus_T
{
	int statusID;
	int integerValue;
	T_alpha charValue;
	int sustainTime;
};

struct StatusValue_T
{
	T_alpha deviceID;
	T_alpha variableID;
	int valueSeq;

	int integerValue;
	T_longstring charValue;
	double floatValue;
};

struct StatusVariable_T
{
	T_alpha deviceID;
	T_alpha variableID;

	T_shortstring description;
	T_alpha unit;
	int valueType;
	double minValue;
	double maxValue;
};

struct StatusDevice_T
{
	T_alpha deviceID;

	T_shortstring description;
};

struct LogMessage_T
{
	int severityLevel;
	T_longstring messageText;
};

struct CrossProfile_T
{
	float Crown[MAX_NUM_MEAS];							// Strip crown   - [µm]
	float Wedge[MAX_NUM_MEAS];							// Strip wedge   - [µm]
	float EdgePos[MAX_NUM_MEAS];						// Edge position - [mm]
	int   CrossProfileMeasNum;							// Number of measurements made by cross profile (max 128)
	float CrossProfileThkPos[MAX_NUM_PROFILE_VALUES];	// Array of measurement positions in cross profile  - [mm]
	float CrossProfileThkVal[MAX_NUM_PROFILE_VALUES];	// Array of thickness measurements in cross profile - [µm]
};

// L2L2 Messages
// -----------------------------------------------------------------------------

// Event L2L2_IDENTIF_REQUEST
struct L2L2_IdentifRequest_T
{
    int IN_COIL_NO;                                     // Input Coil L2 identifier
    T_alpha IN_COIL_ID;                                 // Input Coil L1 identifier
    T_alpha COMBINATION_ID;                             // Combination ID
    short POSITION_CODE;                                // Position code
    T_alpha PARENT_FUNCTION;                            // Parent function
};

struct L2L2_IdentifData_T       //Event: L2L2_IDENTIF_DATA (from REP/WMS/ICS to DSN) (was old PWS pl_identifyinput)
{
    int l2_coil_id;
    T_alpha l1_coil_id;     //T_coil_id
    T_alpha combination_id; //T_comb_id
    short position_code;
    short l1_identif_flag;
    T_alpha parent_function;
};

// Event L2L2_YSCOEFF_REQ
// Event L2L2_YS_POLYCURVE_REQ
struct L2L2_YSCoeffReq_T                                // YS coeff request from PWS
{
    int RequestCnt;                                     // PWS counter

    float Coeff_Ys0;                                    // YS0 coefficient
    float Coeff_B;                                      // B coefficient
    float Coeff_N;                                      // N coefficient
};

// Event L2L2_YSCOEFF_RES
// Event L2L2_YS_POLYCURVE_RES
struct L2L2_YSCoeffRes_T                                // YS coeff answer for PWS
{
    int RequestCnt;                                     // PWS counter
    int RetCode;                                        // 1 = OK, 0 = ERROR

    float Coeff_A0;                                     // A0 coeff. - [MPa]
    float Coeff_A1;                                     // A1 coeff. - [MPa]
    float Coeff_A2;                                     // A2 coeff. - [MPa]
    float Coeff_A3;                                     // A3 coeff. - [MPa]
};

// Event L2L2_BEGIN_OF_PASS
struct L2L2_BeginOfPass_T
{
    int IN_COIL_NO;                                     // Input Coil No
    T_alpha IN_COIL_ID;                                 // Input Coil ID

    int PASS_NO;                                        // Pass number
    int LAST_PASS_FLAG;                                 // Last pass flag
    int LAST_ROLLING_PASS_FLAG;                         // Last rolling (i.e. not recoiling) pass flag

    int DISABLED_STAND;                                 // Disabled stand bitmask (1 = Disabled, 0 = Enabled) - [-] - NOT USED
    int UNCOILER_ID;                                    // Uncoiler position code
    int RECOILER_ID;                                    // Recoiler position code
};

// Event L2L2_END_OF_PASS
struct L2L2_EndOfPass_T
{
    // struct L1L2_EndOfPass_T EndOfPass;

    int IN_COIL_NO;										// Input Coil No
    T_alpha IN_COIL_ID;									// Input Coil ID

    int PASS_NO;										// Sequential number of the pass - [-]
    int LAST_PASS_FLAG;									// Last pass flag
    int LAST_ROLLING_PASS_FLAG;							// Last rolling (i.e. not recoiling) pass flag

    int DISABLED_STAND;									// Disabled stand bitmask (1 = Disabled, 0 = Enabled) - [-] - NOT USED
    int UNCOILER_ID;									// Uncoiler position code
    int RECOILER_ID;									// Recoiler position code

    int AGC_CONTROL_MODE[NUM_STANDS];					// AGC Control Mode: 1=Position; 2=Tension (not used); 3=Recoiling
    int OP_MODE_EN;			 							// Entry Operation Mode - [-]  - NOT USED
    int OP_MODE_EX;										// Exit Operation Mode - [-]   - NOT USED
    //int OP_MODE_STAND;									// Stand Operation Mode - [-]
    float LENGTH_ROLLED[NUM_STANDS];					// Length rolled (for roll data update) - [m]

    int OUT_COIL_CNT;									// Output Coil Counter
    int OUT_COIL_SEQ;									// Output Coil Sequence

	float HEAD_SCRAP_LENGTH;
	float TAIL_SCRAP_LENGTH;
	float HEAD_SCRAP_WEIGHT;
	float TAIL_SCRAP_WEIGHT;

	float TAIL_TILTING[NUM_STANDS];                     // Tilting (average) used during tail out [mm]
	float WEDGE_TILT[NUM_STANDS];                       // Tilting setup due to wedge [mm]

//  int TOTAL_MILL_POWER;				     			// Total mill electrical power - [kWh]
    struct SDStandFeedbackStatData_T RollingData[NUM_STANDS];
};

//// Event L2L2_WELD_EVENT
//struct L2L2_WeldEvent_T
//{
//    int PREV_IN_COIL_NO;								// Previous Input Coil No
//	T_alpha PREV_IN_COIL_ID;							// Previous Input Coil ID
//
//    int NEXT_IN_COIL_NO;								// Next Input Coil No
//	T_alpha NEXT_IN_COIL_ID;							// Next Input Coil ID
//};

// Event L2L2_SLOW_DOWN
struct L2L2_SlowDown_T
{
	//struct L1L2_BeginSlowDown_T BeginSlowDown;

    int IN_COIL_NO;										// Input Coil No
	T_alpha IN_COIL_ID;									// Input Coil ID

	int PASS_NO;										// Pass number
	int LAST_PASS_FLAG;									// Last pass flag
	int LAST_ROLLING_PASS_FLAG;							// Last rolling (i.e. not recoiling) pass flag

	int DISABLED_STAND;									// Disabled stand bitmask (1 = Disabled, 0 = Enabled) - [-] - NOT USED
	int UNCOILER_ID;									// Uncoiler position code
	int RECOILER_ID;									// Recoiler position code

	int SLOW_DOWN_TYPE;									// Full/Low speed slow down message
	struct SDStandFeedbackStatData_T RollingData[NUM_STANDS];
};

// Event L2L2_COIL_DIVIDED
struct L2L2_CoilDivided_T
{
	//struct L1L2_CoilDivided_T CoilDivided;

    int IN_COIL_NO;										// Input Coil No
	T_alpha IN_COIL_ID;									// Input Coil ID

	int PASS_NO;										// Sequential number of the pass - [-]
	int LAST_PASS_FLAG;									// Last pass flag
	int LAST_ROLLING_PASS_FLAG;							// Last rolling (i.e. not recoiling) pass flag

	int DISABLED_STAND;									// Disabled stand bitmask (1 = Disabled, 0 = Enabled) - [-] - NOT USED
	int UNCOILER_ID;									// Uncoiler position code
	int RECOILER_ID;									// Recoiler position code

	int AGC_CONTROL_MODE[NUM_STANDS];					// AGC Control Mode: 1=Position; 2=Tension (not used); 3=Recoiling
	int OP_MODE_EN;										// Entry Operation Mode - [-] - NOT USED
	int OP_MODE_EX;										// Exit Operation Mode - [-]  - NOT USED
	//int OP_MODE_STAND;									// Stand Operation Mode - [-]
	float LENGTH_ROLLED[NUM_STANDS];					// Length rolled (for roll data update) - [m]

	int OUT_COIL_CNT;									// Output Coil Counter
	int OUT_COIL_SEQ;									// Output Coil Sequence
	int CUT_CODE;										// Cut code: 0 = Unexpected cut, 1 = Production cut, 2 = Scrap cut
	int CUT_TYPE;										// Cut type: 1 = Internal cut, 2 = Cut on weld, 3 = Tail cut
	float IN_COIL_LENGTH;                       		// Input Coil (rolled) length - [m]

	float TAIL_TILTING[NUM_STANDS];                     // Tilting (average) used during tail out [mm]
	float WEDGE_TILT[NUM_STANDS];                       // Tilting setup due to wedge [mm]

//	int TOTAL_MILL_POWER;				        		// Total mill electrical power - [kWh]
	struct SDStandFeedbackStatData_T RollingData[NUM_STANDS];
};

// Event L2L2_END_OF_THREADING
struct L2L2_EndThreading_T
{
	struct L1L2_DynamicData_T DynamicDataBeforeEOT;		// Dynamic data before end of threading
	int END_OF_THREADING_STANDS;						// End of threading register
};

// Event L2L2_END_SPEED_UP
struct L2L2_EndSpeedUp_T
{
	// struct L1L2_EndSpeedUp_T EndSpeedUp;

    int IN_COIL_NO;										// Input Coil No
	T_alpha IN_COIL_ID;									// Input Coil ID

	int PASS_NO;										// Pass number
	int LAST_PASS_FLAG;									// Last pass flag
	int LAST_ROLLING_PASS_FLAG;							// Last rolling (i.e. not recoiling) pass flag

	int DISABLED_STAND;									// Disabled stand bitmask (1 = Disabled, 0 = Enabled) - [-] - NOT USED
	int UNCOILER_ID;									// Uncoiler position code
	int RECOILER_ID;									// Recoiler position code

	struct SDStandFeedbackStatData_T RollingData[NUM_STANDS];
};

// Event L2L2_COIL_REPORT
struct L2L2_CoilReport_T
{
	int IN_COIL_NO;										// Input Coil L2 identifier
	T_alpha IN_COIL_ID;									// Input Coil ID
	int PASS_NO;										// Pass Number
	int LAST_ROLLING_PASS_FLAG;                         // Last Rolling Pass (1 = last rolling pass, 0 = general pass) //d.c. 15-12-2015

	int OUT_COIL_CNT;									// Output Coil Counter
	int OUT_COIL_SEQ;									// Output Coil Sequence
//	int PROD_COIL_NUM;									// Output coil Sequence inside input combination

	int NUM_SAMPLES;									// Number of samples contained in the message
	int SAMPLE_BATCH_TYPE;								// Sample batch type: 0 for 1st batch of samples for that coil, 10 for last batch of samples for that coil, 1 to reset old samples
	float SAMPLE_LENGTH;								// Distance from one sample to the next one	- [m]
	struct SpacedSamples_T SpacedSampleData;
};

// Event L2L2_ENTRY_COIL_REPORT
struct L2L2_EntryCoilReport_T
{
	int EN_COIL_NO;
	T_alpha EN_COIL_ID;
	struct EntryCoilRepData_T CoilReportData;

	// C.A. - NEW VERSION 
	/*
	int IN_COIL_NO;										// Input Coil No
	T_alpha IN_COIL_ID;									// Input Coil ID

	int NUM_SAMPLES;									// Number of samples contained in the message
	int SAMPLE_BATCH_TYPE;								// Sample batch type
	float SAMPLE_LENGTH;								// Distance from one sample to the next one	- [m]

	struct EntrySpacedSamples_T SpacedSampleData;
	*/
};

// Event L2L2_PRODUCTION_EVENT
struct L2L2_ProductionEvent_T
{
	int OUT_COIL_NO;									// Output Coil No
	T_alpha OUT_COIL_ID;								// Output Coil ID
	int OUT_COIL_CNT;									// Output Coil Counter
	short RECOILER_ID;									// Recoiler ID			// M. Basic-15.09.2017: add Recoiler ID parameter
};

// Event L2L2_ROLL_CHANGE_CONFIRM
struct L2L2_RollChangeConfirm_T
{
	int STAND_NO;										// Stand number

	T_alpha ACT_ROLL_ID_BotWR; 							// Roll ID code for New Bottom WR	[-]
	T_alpha ACT_ROLL_ID_TopWR;							// Roll ID code for New Top WR		[-]
};

// Event L2L2_ROLL_CHANGE
struct L2L2_RollChange_T
{
	int STAND_NO;										// Stand number
	int STAND_TYPE;										// Stand Type (0= disabled; 1= 4-high; 2= 6-High)
};

// Event: L2L2_ROLL_CHANGE_ACK
struct L2L2_RollChangeAck_T
{
    int STAND_NO;										// Stand number
	int STAND_TYPE;										// Stand Type (0= disabled; 1= 4-high; 2= 6-High)
    int RESULT_CODE;									// Result code
};

// Event: L2L2_ROLL_CHANGE_INFO
struct L2L2_RollInfoReport_T
{
    int     OP_CODE;									// Operation code
	T_alpha ROLL_ID;                                    // Roll identifier
	int     STATUS_CHANGE;                              // Status change
	int     GROUND_FLAG;                                // Ground flag
	T_alpha OP_NAME;                                    // Operator name
}; 

// Event: L2L2_ROLL_CHANGE_REPORT
struct L2L2_RollChangeReportToPWS_T
{
	int STAND_NO;										// Stand number
};

// Event: L2L2_ROLL_CHANGE_WARNING
struct L2L2_RollChangeWarning_T
{
	T_alpha lev2_roll_id[MAX_NUM_ROLLS];
	T_alpha lev1_roll_id[MAX_NUM_ROLLS];
	float lev2_diameter[MAX_NUM_ROLLS];
	float lev1_diameter[MAX_NUM_ROLLS];
};

// Event L2L2_ROLL_DATA_REQ
struct L2L2_RollDataReq_T
{
	//int roll_type;
	T_alpha up_roll_id;
	T_alpha lo_roll_id;
	int stand_no;
};

// Event L2L2_ROLL_DATA_ANS
struct L2L2_RollDataAns_T
{
	T_alpha up_roll_id;
	T_alpha lo_roll_id;
	int stand_no;
	int ret_code;
};

// Event L2L2_OFFLINE_SETUP_REQ
struct L2L2_OfflineSetupReq_T							// Setup request from PWS for Offline setup
{
	int PWSCounter;										// PWS counter

	struct PDI_T PDI;									// PDI
	struct ProcessRules_T ProcessRules;					// Process Rules for setup
//	struct ReductionTable_T ReductionTable;				// Reduction Table
//	struct Trims_T Trims;								// Trims - Tandem only
//	struct PlantStatus_T PlantStatus;

//	/*enum RollingMode_T*/ int RollingMode;			    // Rolling Mode (bright/shotblast) - [enum RollingMode_T] - Tandem only
	/*enum OptimMethod_T*/ int OptimisationMethod;		// Optimisation Method - [enum OptimMethod_T]
//	float ForcedTemperature;							// Temperature in offline setup to be compared with ProcessRulesFromPWS.TEMP_THRESHOLD_HOT.
														// If 0 then the temperature is taken automatically from database as for online setup

	// MANAGED IN ARVEDI, NOT IN YICHANG
	struct RollStatus_T RollStatus[NUM_STANDS];			// Work Rolls status

	//int StandardPassRequired;							// Standard number of required passes
	//struct WeightsPattern_T StandardPattern;			// Standard reduction pattern
};

// L2L2_OFFLINE_SETUP_FLAT_REQ
struct L2L2_OfflineSetupFlatReq_T
{
	int PWSCounter;										// PWS counter

	struct PDI_T PDI;									// PDI
	struct RollStatus_T RollStatus[NUM_STANDS];			// Work Rolls status

	struct ProcRuleFlatness_T    Flatness;
	struct ProcRuleDelFlatness_T DelFlatness;
	struct ProcRuleAFC_T AFC;

 	struct CoilSetup_T	CoilSetup;						// Coil Setup data structure
};

// Event L2L2_OFFLINE_SETUP_RES
// Event L2L2_OFFLINE_SETUP_RES_TM
struct L2L2_OfflineSetupRes_T							// Setup computed by Model for Offline setup
{
	int PWSCounter;										// PWS counter

	int RET_CODE;										// Return code:
														//   0 = Setup from table
														//  +1 = Calculation Success
														//  +2 = Recalculation Success
														//  +3 = Calculation Warning
														//  +4 = Recalculation Warning
														//  -1 = Calculation Fail
														//  -2 = Recalculation Fail

	T_longstring RET_MSG;								// Return message	[-]

	T_alpha MAT_GRADE_ID;								// Material Grade Code
	T_alpha S_ALLOY_CODE;								// Alloy code to be used for configuring the x-ray
	int I_ALLOY_CODE;									// Alloy code to be used for configuring the x-ray

 	struct CoilSetup_T	CoilSetup;						// Coil Setup data structure

	//int StandardPassRequired;							// Standard number of required passes
	//struct WeightsPattern_T StandardPattern;			// Standard reduction pattern
};

// Event L2L2_SETUP_RECALC_REQ
struct L2L2_SetupRecalcReq_T							// Setup request from PWS for Online setup
{
	int PWSCounter;										// PWS counter

	int IN_COIL_NO;										// Input Coil No
	T_alpha IN_COIL_ID;									// Input Coil ID

	int CURR_PASS;										// Pass number of the current pass or the last executed pass.	[-]
	int REC_PASS;										// Pass number from which execute the recalculation	[-]
	float LAST_THK;										// Exit thickness of the pass preceding the pass from which to recalculate the setup.	[mm]
	float TRG_THK;										// Target thickness	[mm]
	int DISABLED_STAND;									// Disabled stand bitmask (1 = Disabled, 0 = Enabled) - [-]
};

// Event L2L2_SETUP_RECALC_RES
struct L2L2_SetupRecalcRes_T							// Setup request from PWS for Online setup
{
	int PWSCounter;										// PWS counter

	int IN_COIL_NO;										// Input Coil No
	T_alpha IN_COIL_ID;									// Input Coil ID

	int RET_CODE;										// Return code:
	T_longstring RET_MSG;								// Return message	[-]
};

// Event L2L2_SETUP_ACK
struct L2L2_SetupAck_T
{
	int COIL_NO;										// Input Coil No
	T_alpha COIL_ID;									// Input Coil ID

	int MODEL_SUCCESS;									// Setup calculation flag
	int SETUP_RESULT;									// Setup calculation flag
};

// Event L2L2_ALLOY_DATA_REQ
struct L2L2_AlloyDataReq_T
{
	int COIL_NO;										// Input Coil No
	T_alpha COIL_ID;									// Input Coil ID
};

// Event L2L2_ONLINE_SETUP_REQ
struct L2L2_OnlineSetupReq_T
{
	int IN_COIL_NO;										// Input Coil No
	T_alpha IN_COIL_ID;									// Input Coil ID
	int DISABLED_STAND;									// Disabled stand bitmask (1 = Disabled, 0 = Enabled) - [-]
	enum ThreadingMode_T THREADING_MODE;				// 1 = threading required; 2 = threading not required
	int AGC_CONTROL_MODE[NUM_STANDS];				    // AGC Control Mode
	int TEMPER_MODE[NUM_STANDS];					    // Temper Mode

	// Coming with Setup Request from Level 1
	int USE_MEASURE;									// Use measures bitmask
//	float TRIMMED_WIDTH_TRG;							// Trimmed entry width target - [mm]
	float MEAS_ENTRY_WDT;								// Measured Entry Coil Width - [mm]
	float MEAS_OUTER_DIAM;								// Measured Entry Coil Outer Diameter - [mm]
	float MEAS_ENTRY_WEIGHT;							// Measured Entry Weight - [kg]

	// Coming with Setup Request from Level 1 - TANDEM/CONTINUOUS MILL ONLY
	enum RollingMode_T SHOTBLAST_MODE;					// 0 = normal rolling, 1 = shotblast rolling
	float SPEED_UP_RATE;								// Target speed-up rate - [mpm/s]
	float SLOW_DOWN_RATE;								// Target slow-down rate - [mpm/s]
	float MILL_CUT_SPEED_TRG;							// Applied target cut exit speed for previous coil - [mpm]

	// Coming with dynamic data from Level 1 - CONTINUOUS MILL ONLY
	float PREV_LIN_TRG_SPEED;							// Previous line target speed (pickling speed in case of a pickling coupled with tandem) - [mpm]
	float ACCU_EXIT_TENS;								// Accumulator exit tension - [kN]
	float ACCU_STRIP_LEN;								// Accumulator strip length - [m]
	float ACCU_CURR_STS;								// Accumulator status - [%]

	int WORKING_MODE;									// Working Mode (Recoiling/Rolling/Skinpass)
	int SETUP_MODE;										// Setup Mode (Model/Table)

	int CROSS_PROFILE_FLAG;                             // Cross profile flag : 0 = do not use measure (use estimated values), 1 = use measure
	int CROWN_TYPE;                                     // Crown type      [mm] - measuring head position from strip edge
	float ESTIMATED_CROWN;                              // Estimated crown [µm]
	float ESTIMATED_WEDGE;                              // Estimated wedge [µm]
    struct CrossProfile_T CrossProfile;

    float BaseTilt[NUM_STANDS];                         // Base (calibration) Tilting setup [mm]
};

// Event L2L2_FLYING_SETUP_REQ
struct L2L2_FlyingSetupReq_T
{
	int IN_COIL_NO;										// Input Coil No
	T_alpha IN_COIL_ID;									// Input Coil ID

	struct L1L2_DynamicData_T DynamicData;
};

// Event L2L2_QUALITY_CALC_REQ
struct L2L2_QualityCalc_T
{
	int OUT_COIL_NO;									// Output Coil No
};

// Event L2L2_QUALITY_RECALC_REQ
struct L2L2_QualityRecalc_T
{
	int PWSCounter;										// PWS counter

	int OUT_COIL_NO;									// Output Coil No
	T_alpha OUT_COIL_ID;								// Output Coil ID
};

// Event L2L2_QUALITY_RECALC_RES
struct L2L2_QualityRecalcRes_T
{
	int PWSCounter;										// PWS counter
	int Result;											// Result code
};

// Event L2L2_RTH_RESET
struct L2L2_RTCReset_T
{
	int STAND_NO;										// Stand number
    T_alpha source_id;									// Source ID
};

// Event L2L2_STRETCH_CURVES_REQ
struct L2L2_StretchCurvesReq_T
{
	int PWSCounter;										// PWS counter

	int StandNo;										// Stand number

	int DateTimeStart;									// Sequence start date. Format: ‘HH24:MM:SS DD-MM-YYYY’ - [secs]
	int DateTimeStop;									// Sequence stop date.	Format: ‘HH24:MM:SS DD-MM-YYYY’ - [secs]
	int IntervalDays;									// Number of days defining time interval(s)
};

// Event L2L2_STRETCH_CURVES_RES
struct L2L2_StretchCurvesRes_T
{
	int PWSCounter;										// PWS counter

	int Result;											// Result (+1 = calculation successful; -1 = calculation unsuccessful)
	T_longstring RetMsg;								// Return message
};

// Event L2L2_OIL_CHANGE
struct L2L2_OilChange_T
{
	int OIL_NO;
};

// Event L2L2_TABLE_SETUP_REQ
struct L2L2_TableSetupReq_T
{
	int PWSCounter;										// PWS counter

	int IN_COIL_NO;										// Input Coil L2 identifier
	T_alpha IN_COIL_ID;									// Input Coil L1 identifier

	T_alpha PRACTICE_ID;								// Practice ID
	int DISABLED_STAND;									// Disabled stand bitmask (1 = Disabled, 0 = Enabled) - [-]
};

// Event L2L2_TABLE_SETUP_ACK
struct L2L2_TableSetupAck_T
{
	int PWSCounter;										// PWS counter

	int RET_CODE;										// 0 = failure, 1 = success
	T_longstring RET_MSG;								// Return message
};

// Event L2L2_REDUCTION_CALC_REQ
struct L2L2_RedPatternReq_T
{
	double ExitThickness;								// Exit thickness [mm]
	double TotalReduction;								// Total reduction [%]

	struct WeightsPattern_T PassWeights;				// Pass Weights data structure
};

// Event L2L2_REDUCTION_CALC_RES
struct L2L2_RedPatternRes_T
{
	float StandReductions[NUM_STANDS][MAX_NUM_PASSES];	// Progressive reductions applied by each stand [%]
};

// Event L2L2_EVN_STATUS
struct L2L2_EvnStatus_T
{
	int numItems;
	struct EvnStatus_T evnStatus[MAX_EVENT_STATUS_ITEMS];
};

// Event L2L2_STATUS_DEVICE
struct L2L2_StatusDevice_T
{
	int numDevices;
	struct StatusDevice_T device[MAX_NUM_STATUS_DEVICES];
};

// Event L2L2_STATUS_VARIABLE
struct L2L2_StatusVariable_T
{
	int numVariables;
	struct StatusVariable_T variable[MAX_NUM_STATUS_VARIABLES];
};

// Event L2L2_DYN_STATUS
struct L2L2_DynStatus_T
{
	int numValues;
	struct StatusValue_T value[MAX_NUM_STATUS_VALUES];
};

// Event L2L2_EVN_LOG
struct L2L2_EvnLog_T
{
	int numMessages;
	struct LogMessage_T message[MAX_NUM_MESSAGES];
};

// Event L2L2_COIL_DATA_REQ
struct L2L2_BCR_DataReq_T
{
    int         request_cnt;
    T_alpha     coil_id;
    T_alpha     job_id;
};

// Event L2L2_COIL_DATA_EVN
struct L2L2_BCR_DataAns_T
{
    int         request_cnt;
    int         l2_coil_id;
    T_alpha     l1_coil_id;
    int         result;
};

// Event L2L2_BARCODE_EVN
struct L2L2_BCR_DataEvn_T
{
    T_alpha barcode;
};

// Event L2L2_BARCODE_RESET
// No data structure defined

// Event L2L2_MOVE_COIL
struct L2L2_MoveCoil_T
{
    T_alpha CoilID;
	T_alpha TrackAreaID;
	int SaddleNo;
	T_alpha TargetTrackAreaID;
	int TargetSaddleNo;
};

// Event L2L2_STAT_DATA_READY
struct L2L2_StatData_Ready_T
{
    T_alpha in_coil_id;									// Input Coil identifier
    int out_coil_cnt;									// Output Coil counter
    T_alpha out_coil_id;								// Output Coil identifier
};

// Event L2L2_XXX
struct L2L2_AnonymCoilIDReq_T
{
	int PWSCounter;
};

// Event L2L2_XXX
struct L2L2_AnonymCoilIDRes_T
{
	int PWSCounter;
	T_alpha CoilID;
};

// Event L2L2_XXX
struct L2L2_PlantDataChanged_T
{
	T_alpha DeviceID;
};

// Event L2L2_XXX
struct L2L2_ProducedCoil_T
{
    int coil_no;
    T_alpha coil_id;
    T_alpha job_id;
};

// Event L2L2_XXX
//struct L2L2_ScheduleStatus_T
//{
//    T_alpha job_id;
//    int status_change;
//    SHORTSTRING reason;
//};

// A.C. 06-05-2008
// Event L2L2_XXX
struct L2L2_InputCoilStatus_T
{
    T_alpha combination_id;
    T_alpha coil_id;
    int status_change;
};

// A.C. 06-05-2008
// Event L2L2_XXX
struct L2L2_UsedInputCoil_T
{
    T_alpha combination_id;
    T_alpha coil_id;
};

//// Event L2L2_ROLL_CHANGE_LEV3
//struct L2L2_RollChangeReport_T
//{
////	T_alpha MountRollId;
//	T_alpha DismountRollId;
////	int Stand_No;
//	int GrindingFlag;
//};

struct L2L2_L3Buffer_T
{
	int	evn_id;
	int L3BufferLen;
	char L3Buffer[6000];
};

struct ProcRuleTM_T
{
	float TARGET_ELONG;
	float MIN_FORCE;
	float MAX_FORCE;
	float TARGET_FORCE;
	float MIN_ELONG;
	float MAX_ELONG;
	float MIN_SPEED;
	float MAX_SPEED;
	int ENTRY_OP_MODE;
	int EXIT_OP_MODE;
	float BOW_TARGET;
};

struct ProcessRulesTM_T
{
	struct ProcRuleTM_T TemperPractice;
	struct ProcRuleMatTen_T MatTen;
	struct ProcRuleEnTenpractice_T EnTenpractice;
	struct ProcRuleDelTenpractice_T DelTenpractice;
};

/*
struct TemperSetupHeader_T
{
	float ENTRY_WDT;									// Entry Coil Width - [mm]
	float ENTRY_THK;									// Entry Coil Thickness - [mm]
	float ENTRY_LENGTH;									// Entry Coil Length - [m]
	float ENTRY_WEIGHT;									// Entry Coil Weight - [kg]

	float COIL_OUT_DIA;									// Entry Coil Outer Diameter - [mm]
	float TRG_INN_DIAM;									// Inner diameter for the target coil - [mm]

	float YIELD_STRESS;									// Yield Stress - [MPa]

	int SOURCE_CODE_ID;									// Source Process Code ID - [-]
	int DEST_CODE_ID;									// Destination Process Code ID - [-]

	T_alpha MATERIAL_GRADE_ID;							// Material Grade ID - [-]
//	T_alpha S_ALLOY_CODE;	// C.A. NEW
//	int I_ALLOY_CODE;		// C.A. NEW
};
*/

/*
struct TemperSetupData_T
{
	int CONTROL_MODE;									// Control Mode - [-]
														//  - 0 = elongation set
														//  - 1 = force set

	int TEMPER_MODE;									// Temper Mill Mode - [-]
														//  - 0 = dry
														//  - 1 = wet

	float FORCE_LS;										// Force at low speed - [kN]
	float FORCE_FS;										// Force at full speed - [kN]
	float WR_BEND_REF;									// Bending - [kN]
	float ELONGATION;									// Elongation - [%]
	float EN_TEN;										// Entry Tension - [kN]
	float EX_TEN;										// Exit Tension - [kN]
	float LOW_SPEED;									// Low Speed - [m/min]
	float FULL_SPEED;									// Full Speed - [m/min]

	int EN_OPMODE;										// 1 = Gear Ratio=5; 2 = Gear Ratio=10; - [-]
	int EX_OPMODE;										// 1 = Gear Ratio=5; 2 = Gear Ratio=10; - [-]

	float GAIN_ELONG_TO_FORCE_LS;						// Gain of Elongation with respect to Force at low speed - [kN/%]
	float GAIN_ELONG_TO_FORCE_FS;						// Gain of Elongation with respect to Force at full speed - [kN/%]
	float GAIN_SPEED_TO_FORCE_LS;						// Gain of Speed with respect to Force at low speed - [kN/mpm]
	float GAIN_SPEED_TO_FORCE_FS;						// Gain of Speed with respect to Force at full speed - [kN/mpm]

	float WR_BEND_FORCE_SLOPE;							// Bending/Force slope - [-]

	float TAPER_OVER_TENS;								// Taper over tension - [%]
	float TAPER_EXP_DIAM1;								// Taper expire diameter 1 - [%]
	float TAPER_EXP_DIAM2;								// Taper expire diameter 2 - [%]

	float WR_TORQUE;									// Work Roll Torque - [kNm]
	float POWER;										// Motor Power - [kW]
	float FSLIP;										// Forward Slip - [-]

	float THD_EN_TEN;									// Threading Entry Tension - [kN]
	float THD_FORCE;									// Threading Rolling Force - [kN]

	int EN_BRIDLE_MODE;									// Entry Bridle Mode - [-]
	float POR_TEN;										// Pay-off Reel Tension - [kN]

	float BOW_TARGET;					// C.A. NEW		// BOW Target

//	float FORCE_SENSPOLY[5];			// C.A. NEW		// Force sensitivity coefficients - [-]
//	float TILT_SENSPOLY[5];				// C.A. NEW		// Tilting sensitivity coefficients - [-]
//	float WRB_SENSPOLY[5];				// C.A. NEW		// WRB sensitivity coefficients - [-]
};
*/

// Event L2L2_OFFLINE_SETUP_REQ_TM
struct L2L2_OfflineSetupReqTM_T
{
	int	PWSCounter;

	int CONTROL_MODE;									//	[-]		Control Mode
	int TEMPER_MODE;									//	[-]		Temper Mill Mode (0=dry; 1=wet)

	struct PDI_T PDIForSetup;
	struct ProcessRulesTM_T ProcessRulesForSetup;
};

struct L2L2_DynamicData_T
{
    long    COIL_NO;                        // Coil No
    T_alpha COIL_ID;                        // Coil ID
    long    PASS_NO;                        // Sequential pass number of the coil currently rolled
    long    DISABLED_STAND;                 // Bitmask
    long    MILL_STATUS;                    // Bitmask
    long    STAND_STATUS;                   // Bitmask
    long    AGC_STS;                        // AGC status
    long    AFC_STS;                        // AGC status
    float   SAMPLE_OFFSET;                  // Offset from the head of the coil of material already rolled - [m]
    float   SAMPLE_EN_OFFSET;               // Offset from the head of the coil of material uncoiled - [m]
    float   THK[NUM_STANDS+1];              // Thickness (in rolling direction) - [mm]
    float   GAP[NUM_STANDS];                // Roll Gap Center Position - [mm]
    float   TRG_THK[NUM_STANDS];            // Target thickness - [mm]
    float   FORCE[NUM_STANDS];              // Total Rolling Force - [kN]
    float   DIFF_FORCE[NUM_STANDS];         // Differential (DS-NDS) Total Rolling Force - [kN]
    float   MOTOR_TORQUE[NUM_STANDS+2];     // Motor torque:  1=Unrecoiler Reel, 2=Stand #1, 3=Stand #2, 4=Recoiler Reel - [Nm]
    float   MOTOR_CURRENT[NUM_STANDS+2];    // Motor current: 1=Unrecoiler Reel, 2=Stand #1, 3=Stand #2, 4=Recoiler Reel - [A]
    float   MOTOR_POWER[NUM_STANDS+2];      // Motor power:   1=Unrecoiler Reel, 2=Stand #1, 3=Stand #2, 4=Recoiler Reel - [kW]
    float   TILTING[NUM_STANDS];            // Tilting - [mm]
    float   TENSION[NUM_STANDS+1];          // Specific Tension (in rolling direction) - [MPa]
  //float   DIFF_TENSION;                   // Differential Specific Tension  - [MPa]
    float   MILL_SPEED[NUM_STANDS];         // Mill Speed - [mpm]
    float   STRIP_SPEED[NUM_STANDS+1];      // Strip Speed - [mpm]
    float   WRB[NUM_STANDS];                // Work Roll Bending - [kN]
    float   IRB[NUM_STANDS];                // Intermediate Roll Bending - [kN]
    float   IR_SHIFT[NUM_STANDS];           // Intermediate Roll Shifting - [mm]
    float   MEAS_WIDTH;                     // Measured Width - [mm]
    float   MEAS_SHAPE[NUM_USED_SHAPE];     // Measured Shape - [MPa]
    float   TRG_SHAPE[NUM_USED_SHAPE];      // Target Shape - [MPa]
    float   TRG_SHAPE_BOW;                  // Target shape bow [I-Units]
    float   TRG_SHAPE_QB;                   // Target shape qb [I-Units]
    float   SPRAY_SUPPLY_FLOW[NUM_STANDS];
    float   SPRAY_SUPPLY_TEMP[NUM_STANDS];
    float   SPRAY_SUPPLY_PRES[NUM_STANDS];
};

//L2L2_MILL_TREND_BUFFER
struct L2L2_TrendBuffer_T //#FD 20120222 TrendMng, 3D integration
{
    char    coil_id[32];
    int     coil_no;
    int     closed_loop_enabled;            // Closed loop enabled flag: 0=disabled; 1=enabled [-]
    float   coat_weight_target;             // L1 setpoint [g/m2]
    float   sample_position_offset;
    float   sample_distance;
    float   strip_speed;                    // Strip speed [mpm]

    float   trend_buffer[MAX_USED_SAMPLES][MAX_NUM_SIGNALS];
};

#define CrossProfileDim 10 //#FD 20120222 TrendMng, 3D integration

/*
struct L2L2_OfflineSetupTM_T
{
    int	PWSCounter;

    int	RET_CODE;                           //	[-]	Return code
    T_longstring RET_MESSAGE;               //	[-]	Return message

    struct TemperSetupHeader_T NextCoilSetupHeader;
    struct TemperSetupData_T NextCoilTemperSetup;
};
*/

// Event L2L2_ROLL_DATA_UPDATE
struct L2L2_RollDataUpd_T
{
	int OUT_COIL_NO; // Output PIECE_NO
};

// Feedback Data
typedef struct
{
	float stripWidth;					// Strip width measured by shapemeter - [mm]
	float entryThk;						// Thickness (order by rolling direction): 0 -> Entry Thk 1 -> Interstand Thk 2 -> Exit Thk - [mm]
	float exitThk;						// Thickness (order by rolling direction): 0 -> Entry Thk 1 -> Interstand Thk 2 -> Exit Thk - [mm]

	float millSpeed;					// Mill Speed (order by rolling direction): 0 -> Entry stand 1 -> Exit stand - [m/s]
	float stripSpeed;					// Strip Speed (order like THK) - [m/s]
	float rollingForce;					// Total Rolling Force (order like MILL_SPEED) - [kN]
	float frictionCoeff;				// Friction Coefficient - [-]
	float TRollBiteExit;				// Strip Exit Temperature - [degC]
	float contactArc;					// Contact Arc (from setup) - [mm]
	float motorTorque;					// Total Main Motor Torque (order like MILL_SPEED) - [Nm]
	float motorPower;					// Total Main Motor Power (order like MILL_SPEED) - [kW]
	float gearRatio;					// Gear Ratio

	float spraySuppTemp;				// Roll Coolant Water Temperature (in rolling direction) - [degC]
	float spraySuppPres;				// Roll Coolant Water Pressure (in rolling direction) - [bar]

	float WREntryCoolingFlow;			// Work Roll Cooling Flow - [m3/h]
	float RTCEntryMiddleCoolingStatus;	// RTC entry cooling status middle - [%]
	float RTCEntryIntermCoolingStatus;	// RTC entry cooling status intermediate - [%]
	float RTCEntryExternCoolingStatus;	// RTC entry cooling status wide - [%]

	float WRExitCoolingFlow;			// Work Roll Exit Cooling Flow - [m3/h]
	float RTCExitMiddleCoolingStatus;	// RTC exit cooling status middle - [%]
	float RTCExitIntermCoolingStatus;	// RTC exit cooling status intermediate - [%]
	float RTCExitExternCoolingStatus;	// RTC exit cooling status wide - [%]

	float RTCSelectCoolingMainStatus;						 // RTC selective cooling main status for stand 5 - [%]
	float RTCBasicCoolingStatus[RTC_NUM_BASIC_NOZZLES];		 // RTC basic cooling status for stand 5 - [%]
	float RTCSelectiveCoolingStatus[RTC_NUM_SELECT_NOZZLES]; // RTC selective cooling status for stand 5 - [%]

	float WRShifting; // Work Roll Shifting (order like GAP) - [mm] - NOT USED
	float stripCenterLinePos;
	float RTCBasicNozzleStatus[RTC_NUM_BASIC_NOZZLES];
	float RTCSelectNozzleStatus[RTC_NUM_SELECT_NOZZLES];

} RTC_DYN_DATA_T;

typedef struct
{
	int inPieceNo; // Input Piece No
	ALPHA inPieceID; // Input Piece ID
	int ghostFlag; // Input Piece Ghost Flag

	int numCoolingSamples; // Total amount of Cooling Samples
	int totCoolingTime; // Total Cooling Time - [ms]
	RTC_DYN_DATA_T RCTAvgCoolingData; // Average Cooling Data

	int numRollingSamples; // Total amount of rolling samples
	int totRollingTime; // Total Rolling Time - [ms]
	RTC_DYN_DATA_T RCTAvgRollingData; // Average Cooling Data

} RTC_AVG_STAND_DYN_DATA_T;

typedef struct
{
	DATEINT firstRTCMillSampleEvnDate;
	DATEINT lastRTCMillSampleEvnDate;

	RTC_AVG_STAND_DYN_DATA_T RTCAvgStandDynData[NUM_STANDS];

} RTC_AVG_MILL_DYN_DATA_T;

// Event L2L2_RTC_SIM_DATA_RES
struct L2L2_RTCSimDataRes_T
{
	RTC_AVG_MILL_DYN_DATA_T RTCAvgMillDynData;
};

// Event L2L2_BUILD_ID_REQUEST
struct L2L2_BuildIdReq_T
{
	ALPHA   in_piece_id;
};

// Event L2L2_BUILD_ID_RESULT
struct L2L2_BuildIdRes_T
{
	ALPHA   out_piece_id;
};
#endif