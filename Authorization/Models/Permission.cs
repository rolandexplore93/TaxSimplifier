using Domain.Enums;

namespace Authorization.Models;

/// <summary>
/// Defines a permission as a combination of Method + Resource
/// </summary>
public class Permission
{
    public AuthorizationMethod Method { get; set; }
    public AuthorizationResource Resource { get; set; }

    public Permission(AuthorizationMethod method, AuthorizationResource resource)
    {
        Method = method;
        Resource = resource;
    }

    public override string ToString()
    {
        return $"{Method}:{Resource}";
    }

    public override bool Equals(object? obj)
    {
        if (obj is Permission other)
        {
            return Method == other.Method && Resource == other.Resource;
        }
        return false;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Method, Resource);
    }
}

/// <summary>
/// Maps roles to their permissions
/// </summary>
public static class RolePermissions
{
    private static readonly Dictionary<UserRole, List<Permission>> _rolePermissionMap = new()
    {
        // ADMIN - Full access to everything
        {
            UserRole.Admin,
            new List<Permission>
            {
                // Super Admin 
                new(AuthorizationMethod.Write, AuthorizationResource.Admin),

                // User Management
                new(AuthorizationMethod.Read, AuthorizationResource.Users),
                new(AuthorizationMethod.Write, AuthorizationResource.Users),
                new(AuthorizationMethod.Update, AuthorizationResource.Users),
                new(AuthorizationMethod.Delete, AuthorizationResource.Users),
    
                // Role Management
                new(AuthorizationMethod.Read, AuthorizationResource.Roles),
                new(AuthorizationMethod.Write, AuthorizationResource.Roles),
                new(AuthorizationMethod.Update, AuthorizationResource.Roles),
                new(AuthorizationMethod.Delete, AuthorizationResource.Roles),
        
                // Tax Management - Full access
                new(AuthorizationMethod.Read, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Write, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Update, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Delete, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Approve, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Reject, AuthorizationResource.TaxReturns),

                // TaxCategory
                new(AuthorizationMethod.Read, AuthorizationResource.TaxCategory),
                new(AuthorizationMethod.Write, AuthorizationResource.TaxCategory),
                new(AuthorizationMethod.Update, AuthorizationResource.TaxCategory),
                new(AuthorizationMethod.Delete, AuthorizationResource.TaxCategory),

                // FMTClass
                new(AuthorizationMethod.Read, AuthorizationResource.FMTClass),
                new(AuthorizationMethod.Write, AuthorizationResource.FMTClass),
                new(AuthorizationMethod.Update, AuthorizationResource.FMTClass),
                new(AuthorizationMethod.Delete, AuthorizationResource.FMTClass),

                // Exchange Rates
                new(AuthorizationMethod.Read, AuthorizationResource.ExchangeRates),
                new(AuthorizationMethod.Write, AuthorizationResource.ExchangeRates),
                new(AuthorizationMethod.Update, AuthorizationResource.ExchangeRates),
                new(AuthorizationMethod.Delete, AuthorizationResource.ExchangeRates),

                //// Coupon Codes
                new(AuthorizationMethod.Read, AuthorizationResource.CouponCodes),
                new(AuthorizationMethod.Write, AuthorizationResource.CouponCodes),
                new(AuthorizationMethod.Update, AuthorizationResource.CouponCodes),
                new(AuthorizationMethod.Delete, AuthorizationResource.CouponCodes),

                // Waitlists
                new(AuthorizationMethod.Read, AuthorizationResource.Waitlists),
                new(AuthorizationMethod.Write, AuthorizationResource.Waitlists),
                new(AuthorizationMethod.Delete, AuthorizationResource.Waitlists),
                new(AuthorizationMethod.Export, AuthorizationResource.Waitlists),

                // Payments
                 new(AuthorizationMethod.Read, AuthorizationResource.Payments),
                new(AuthorizationMethod.Write, AuthorizationResource.Payments),

                // Feature Entitlements
                new(AuthorizationMethod.Read, AuthorizationResource.FeatureEntitlements),
                new(AuthorizationMethod.Update, AuthorizationResource.FeatureEntitlements),

                new(AuthorizationMethod.Write, AuthorizationResource.Feedback),

                // VAT
                new(AuthorizationMethod.Read, AuthorizationResource.VATRecords),
                new(AuthorizationMethod.Update, AuthorizationResource.VATRecords),
                new(AuthorizationMethod.Approve, AuthorizationResource.VATRecords),

                // TPC (Admin oversight of TPN-owned clients)
                new(AuthorizationMethod.Read, AuthorizationResource.TPC),
                new(AuthorizationMethod.Write, AuthorizationResource.TPC),
                new(AuthorizationMethod.Update, AuthorizationResource.TPC),
                new(AuthorizationMethod.Activate, AuthorizationResource.TPC),

                // Transaction Proof (uploaded receipts/proof for bookkeeping)
                new(AuthorizationMethod.Read, AuthorizationResource.TransactionProof),
                new(AuthorizationMethod.Write, AuthorizationResource.TransactionProof),
                new(AuthorizationMethod.Delete, AuthorizationResource.TransactionProof),

                // Service Intents (admin visibility into pending intents)
                new(AuthorizationMethod.Read, AuthorizationResource.ServiceIntents),
                new(AuthorizationMethod.Update, AuthorizationResource.ServiceIntents),

                // Referrals (admin reward-tier maintenance and dashboards)
                new(AuthorizationMethod.Read, AuthorizationResource.Referrals),
                new(AuthorizationMethod.Write, AuthorizationResource.Referrals),
                new(AuthorizationMethod.Update, AuthorizationResource.Referrals),

                // System-wide admin operations (backfills, syncs, manual fulfilment, purges)
                new(AuthorizationMethod.Execute, AuthorizationResource.Admin)
            }
        },

        // SUPPORT - Read access + limited updates
        {
            UserRole.Support,
            new List<Permission>
            {
                new(AuthorizationMethod.Read, AuthorizationResource.Users),
                new(AuthorizationMethod.Write, AuthorizationResource.Users),
                new(AuthorizationMethod.Update, AuthorizationResource.Users),

                new(AuthorizationMethod.Read, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Read, AuthorizationResource.BankStatements),
                new(AuthorizationMethod.Read, AuthorizationResource.TransactionProof),
                new(AuthorizationMethod.Read, AuthorizationResource.Waitlists),
                new(AuthorizationMethod.Read, AuthorizationResource.ServiceIntents),
                new(AuthorizationMethod.Read, AuthorizationResource.Referrals),

                new(AuthorizationMethod.Write, AuthorizationResource.Feedback),

                // VAT
                new(AuthorizationMethod.Read, AuthorizationResource.VATRecords),
                new(AuthorizationMethod.Update, AuthorizationResource.VATRecords)
            }
        },

        // DEVELOPER - Technical access for testing/debugging
        {
            UserRole.Developer,
            new List<Permission>
            {
                new(AuthorizationMethod.Read, AuthorizationResource.Users),
                new(AuthorizationMethod.Write, AuthorizationResource.Users),
                new(AuthorizationMethod.Update, AuthorizationResource.Users),

                new(AuthorizationMethod.Read, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Read, AuthorizationResource.Waitlists),
                new(AuthorizationMethod.Write, AuthorizationResource.Waitlists),
                new(AuthorizationMethod.Import, AuthorizationResource.Waitlists),
                new(AuthorizationMethod.Export, AuthorizationResource.Waitlists),

                new(AuthorizationMethod.Write, AuthorizationResource.Feedback),

                // VAT
                new(AuthorizationMethod.Read, AuthorizationResource.VATRecords),
                new(AuthorizationMethod.Update, AuthorizationResource.VATRecords)
            }
        },

        // SALES - Waitlist & lead management
        {
            UserRole.Sales,
            new List<Permission>
            {
                new(AuthorizationMethod.Read, AuthorizationResource.Waitlists),
                new(AuthorizationMethod.Write, AuthorizationResource.Waitlists),
                new(AuthorizationMethod.Export, AuthorizationResource.Waitlists),

                new(AuthorizationMethod.Write, AuthorizationResource.Feedback),

                // VAT
                new(AuthorizationMethod.Read, AuthorizationResource.VATRecords),
                new(AuthorizationMethod.Update, AuthorizationResource.VATRecords)
            }
        },

        // TAXPAYER (TP) - Own data only
        {
            UserRole.TaxPayer,
            new List<Permission>
            {
                new(AuthorizationMethod.Read, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Write, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Update, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Delete, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Activate, AuthorizationResource.TaxReturns),

                new(AuthorizationMethod.Read, AuthorizationResource.BankStatements),
                new(AuthorizationMethod.Write, AuthorizationResource.BankStatements),
                new(AuthorizationMethod.Delete, AuthorizationResource.BankStatements),

                new(AuthorizationMethod.Read, AuthorizationResource.TransactionProof),
                new(AuthorizationMethod.Write, AuthorizationResource.TransactionProof),
                new(AuthorizationMethod.Delete, AuthorizationResource.TransactionProof),

                new(AuthorizationMethod.Read, AuthorizationResource.Payments),
                new(AuthorizationMethod.Write, AuthorizationResource.Payments),

                new(AuthorizationMethod.Read, AuthorizationResource.ServiceIntents),
                new(AuthorizationMethod.Update, AuthorizationResource.ServiceIntents),

                new(AuthorizationMethod.Read, AuthorizationResource.Referrals),
                new(AuthorizationMethod.Write, AuthorizationResource.Referrals),

                new(AuthorizationMethod.Write, AuthorizationResource.Feedback),

                // VAT
                new(AuthorizationMethod.Read, AuthorizationResource.VATRecords),
                new(AuthorizationMethod.Update, AuthorizationResource.VATRecords)
            }
        },

        // TAX_PRACTITIONER_CLIENT (TPC) - are clients created and belonging to each TPN
        // Access to their own data (assigned by TAX_PRACTITIONER)
        {
            UserRole.TaxPractitionerClient,
            new List<Permission>
            {
                new(AuthorizationMethod.Read, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Write, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Update, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Activate, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Read, AuthorizationResource.BankStatements),
                new(AuthorizationMethod.Write, AuthorizationResource.BankStatements),
                new(AuthorizationMethod.Read, AuthorizationResource.TransactionProof),
                new(AuthorizationMethod.Write, AuthorizationResource.TransactionProof),
                new(AuthorizationMethod.Delete, AuthorizationResource.TransactionProof),
                new(AuthorizationMethod.Read, AuthorizationResource.ServiceIntents),
                new(AuthorizationMethod.Update, AuthorizationResource.ServiceIntents),
                new(AuthorizationMethod.Read, AuthorizationResource.Referrals),
                new(AuthorizationMethod.Write, AuthorizationResource.Referrals),
                new(AuthorizationMethod.Write, AuthorizationResource.Feedback),
                // VAT
                new(AuthorizationMethod.Read, AuthorizationResource.VATRecords),
                new(AuthorizationMethod.Update, AuthorizationResource.VATRecords)
            }
        },

        // TAX_EXPERT_LEAD (TEL) - Senior 
        {
            UserRole.TaxExpertLead,
            new List<Permission>
            {
                new(AuthorizationMethod.Read, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Write, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Update, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Approve, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Reject, AuthorizationResource.TaxReturns),

                new(AuthorizationMethod.Read, AuthorizationResource.BankStatements),
                new(AuthorizationMethod.Write, AuthorizationResource.BankStatements),

                new(AuthorizationMethod.Read, AuthorizationResource.TransactionProof),
                new(AuthorizationMethod.Write, AuthorizationResource.TransactionProof),

                new(AuthorizationMethod.Write, AuthorizationResource.Feedback),

                // VAT
                new(AuthorizationMethod.Read, AuthorizationResource.VATRecords),
                new(AuthorizationMethod.Update, AuthorizationResource.VATRecords),
                new(AuthorizationMethod.Approve, AuthorizationResource.VATRecords)
            }
        },

        // TAX_EXPERT (TE) - Client data access
        {
            UserRole.TaxExpert,
            new List<Permission>
            {
                new(AuthorizationMethod.Read, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Write, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Update, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Read, AuthorizationResource.BankStatements),
                new(AuthorizationMethod.Write, AuthorizationResource.BankStatements),

                new(AuthorizationMethod.Read, AuthorizationResource.TransactionProof),
                new(AuthorizationMethod.Write, AuthorizationResource.TransactionProof),

                new(AuthorizationMethod.Write, AuthorizationResource.Feedback),

                // VAT
                new(AuthorizationMethod.Read, AuthorizationResource.VATRecords),
                new(AuthorizationMethod.Update, AuthorizationResource.VATRecords)
            }
        },

        // TAX_PRACTITIONER (TPN) - are external tax practitioners who already have their clients and bring them to our system.
        // Independent tax professionals with client management capabilities (assign clients, view client data, etc.)
        {
            UserRole.TaxPractitioner,
            new List<Permission>
            {
                new(AuthorizationMethod.Read, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Write, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Update, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Approve, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Reject, AuthorizationResource.TaxReturns),

                new(AuthorizationMethod.Read, AuthorizationResource.BankStatements),
                new(AuthorizationMethod.Write, AuthorizationResource.BankStatements),

                new(AuthorizationMethod.Write, AuthorizationResource.Feedback),

                // VAT
                new(AuthorizationMethod.Read, AuthorizationResource.VATRecords),
                new(AuthorizationMethod.Update, AuthorizationResource.VATRecords),
                new(AuthorizationMethod.Approve, AuthorizationResource.VATRecords),

                // TPC Management
                new(AuthorizationMethod.Read, AuthorizationResource.TPC),
                new(AuthorizationMethod.Write, AuthorizationResource.TPC),
                new(AuthorizationMethod.Update, AuthorizationResource.TPC),
                new(AuthorizationMethod.Activate, AuthorizationResource.TPC),

                // Transaction proofs uploaded on behalf of TPC clients
                new(AuthorizationMethod.Read, AuthorizationResource.TransactionProof),
                new(AuthorizationMethod.Write, AuthorizationResource.TransactionProof),
                new(AuthorizationMethod.Delete, AuthorizationResource.TransactionProof),

                // Payments (TPN funds activation for selected client tax profiles)
                new(AuthorizationMethod.Read, AuthorizationResource.Payments),
                new(AuthorizationMethod.Write, AuthorizationResource.Payments)
            }
        }
    };

    public static List<Permission> GetPermissionsForRole(UserRole role)
    {
        return _rolePermissionMap.TryGetValue(role, out var permissions)
            ? permissions
            : new List<Permission>();
    }

    public static bool HasPermission(UserRole role, AuthorizationMethod method, AuthorizationResource resource)
    {
        var permissions = GetPermissionsForRole(role);
        return permissions.Any(p => p.Method == method && p.Resource == resource);
    }

    public static bool HasPermission(IEnumerable<UserRole> roles, AuthorizationMethod method, AuthorizationResource resource)
    {
        return roles.Any(role => HasPermission(role, method, resource));
    }
}
