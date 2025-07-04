namespace Kepri.Infrastructure.Inverters.Solis.Requests;

public enum ECommandIDs
{
    CheckFirmware = 6798,
    SetInverterTime = 56,
    
    // CIDs for the older firmware
    SetCharge = 103,
    ReadChargeState = 4643,

    // CIDs for the newer firmware
    ChargeSlot1_Time = 5946,
    ChargeSlot1_Amps = 5948,
    ChargeSlot1_SOC = 5928,
    
    DischargeSlot1_Time = 5964,
    DischargeSlot1_Amps = 5967,
    DischargeSlot1_SOC = 5965,
}