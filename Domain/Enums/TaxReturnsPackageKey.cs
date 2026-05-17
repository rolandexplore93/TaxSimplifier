namespace Domain.Enums;

public enum TaxReturnsPackageKey
{
    // Individual PIT
    ClassA_Individual = 1001,
    ClassB_Individual = 1002,
    ClassC_Individual = 1003,
    ClassD_Individual = 1004,
    ClassE_Individual = 1005,

    // Business PIT
    ClassA_Business = 2001,
    ClassB_Business = 2002,
    ClassC_Business = 2003,
    ClassD_Business = 2004,
    ClassE_Business = 2005,

    // CIT - Limited Liability Companies (LLC)
    ClassA_LLC = 3001,
    ClassB_LLC = 3002,
    ClassC_LLC = 3003,
    ClassD_LLC = 3004,
    ClassE_LLC = 3005,

    // CIT - Public Liability Companies (PLC)
    ClassA_PLC = 4001,
    ClassB_PLC = 4002,
    ClassC_PLC = 4003,
    ClassD_PLC = 4004,
    ClassE_PLC = 4005,

    // NGO - Limited by Guarantee
    ClassA_NGO_GTE = 5001,
    ClassB_NGO_GTE = 5002,
    ClassC_NGO_GTE = 5003,
    ClassD_NGO_GTE = 5004,
    ClassE_NGO_GTE = 5005,

    // NGO - Incorporated Trustees
    ClassA_NGO_IT = 6001,
    ClassB_NGO_IT = 6002,
    ClassC_NGO_IT = 6003,
    ClassD_NGO_IT = 6004,
    ClassE_NGO_IT = 6005
}


