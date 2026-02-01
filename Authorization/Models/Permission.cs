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
                new(AuthorizationMethod.Read, AuthorizationResource.TaxProfiles),
                new(AuthorizationMethod.Write, AuthorizationResource.TaxProfiles),
                new(AuthorizationMethod.Update, AuthorizationResource.TaxProfiles),
                new(AuthorizationMethod.Delete, AuthorizationResource.TaxProfiles),

                new(AuthorizationMethod.Read, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Write, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Update, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Delete, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Approve, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Reject, AuthorizationResource.TaxReturns),

                // TaxFilingCases
                new(AuthorizationMethod.Read, AuthorizationResource.TaxFilingCases),
                new(AuthorizationMethod.Write, AuthorizationResource.TaxFilingCases),
                new(AuthorizationMethod.Update, AuthorizationResource.TaxFilingCases),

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

                // Reports & Analytics
                new(AuthorizationMethod.Read, AuthorizationResource.Reports),
                new(AuthorizationMethod.Execute, AuthorizationResource.Reports),
                new(AuthorizationMethod.Export, AuthorizationResource.Reports),
                new(AuthorizationMethod.Read, AuthorizationResource.AuditLogs),
                new(AuthorizationMethod.Export, AuthorizationResource.AuditLogs),
        
                // System Administration
                //new(AuthorizationMethod.Read, AuthorizationResource.SystemAdministration),
                //new(AuthorizationMethod.Write, AuthorizationResource.SystemAdministration),
                //new(AuthorizationMethod.Update, AuthorizationResource.SystemAdministration),
    
                // Waitlists
                new(AuthorizationMethod.Read, AuthorizationResource.Waitlists),
                new(AuthorizationMethod.Write, AuthorizationResource.Waitlists),
                new(AuthorizationMethod.Delete, AuthorizationResource.Waitlists),
                new(AuthorizationMethod.Export, AuthorizationResource.Waitlists),

                // Payments
                 new(AuthorizationMethod.Read, AuthorizationResource.Payments),
                new(AuthorizationMethod.Write, AuthorizationResource.Payments)
            }
        },

        // SUPPORT - Read access + limited updates
        {
            UserRole.Support,
            new List<Permission>
            {
                new(AuthorizationMethod.Read, AuthorizationResource.Users),
                new(AuthorizationMethod.Read, AuthorizationResource.TaxProfiles),
                new(AuthorizationMethod.Read, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Read, AuthorizationResource.TaxDocuments),
                new(AuthorizationMethod.Read, AuthorizationResource.Consultations),
                new(AuthorizationMethod.Write, AuthorizationResource.Consultations),
                new(AuthorizationMethod.Read, AuthorizationResource.Waitlists),
                new(AuthorizationMethod.Read, AuthorizationResource.Reports)
            }
        },

        // DEVELOPER - Technical access for testing/debugging
        {
            UserRole.Developer,
            new List<Permission>
            {
                new(AuthorizationMethod.Read, AuthorizationResource.Users),
                new(AuthorizationMethod.Read, AuthorizationResource.TaxProfiles),
                new(AuthorizationMethod.Read, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Read, AuthorizationResource.AuditLogs),
                new(AuthorizationMethod.Read, AuthorizationResource.Waitlists),
                new(AuthorizationMethod.Write, AuthorizationResource.Waitlists),
                new(AuthorizationMethod.Import, AuthorizationResource.Waitlists),
                new(AuthorizationMethod.Export, AuthorizationResource.Waitlists),
                new(AuthorizationMethod.Read, AuthorizationResource.Settings),
                new(AuthorizationMethod.Update, AuthorizationResource.Settings)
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
                new(AuthorizationMethod.Read, AuthorizationResource.Reports),
                new(AuthorizationMethod.Execute, AuthorizationResource.Reports)
            }
        },

        // TAXPAYER - Own data only
        {
            UserRole.TaxPayer,
            new List<Permission>
            {
                new(AuthorizationMethod.Update, AuthorizationResource.Users),
                
                new(AuthorizationMethod.Read, AuthorizationResource.TaxProfiles),
                new(AuthorizationMethod.Update, AuthorizationResource.TaxProfiles),

                new(AuthorizationMethod.Read, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Write, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Update, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Delete, AuthorizationResource.TaxReturns),

                new(AuthorizationMethod.Read, AuthorizationResource.TaxDocuments),
                new(AuthorizationMethod.Write, AuthorizationResource.TaxDocuments),
                new(AuthorizationMethod.Delete, AuthorizationResource.TaxDocuments),
                new(AuthorizationMethod.Read, AuthorizationResource.Payments),
                new(AuthorizationMethod.Write, AuthorizationResource.Payments)
            }
        },

        // TAX_EXPERT_LEAD - Manage team + client data
        {
            UserRole.TaxExpertLead,
            new List<Permission>
            {
                new(AuthorizationMethod.Read, AuthorizationResource.TaxProfiles), // All clients
                new(AuthorizationMethod.Read, AuthorizationResource.TaxReturns), // All clients
                new(AuthorizationMethod.Update, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Approve, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Reject, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Read, AuthorizationResource.TaxDocuments),
                new(AuthorizationMethod.Write, AuthorizationResource.TaxDocuments),
                new(AuthorizationMethod.Read, AuthorizationResource.Reports),
                new(AuthorizationMethod.Execute, AuthorizationResource.Reports),
                new(AuthorizationMethod.Read, AuthorizationResource.TaxExperts),
                new(AuthorizationMethod.Write, AuthorizationResource.TaxExperts),
                new(AuthorizationMethod.Read, AuthorizationResource.TaxFilingCases),
                new(AuthorizationMethod.Write, AuthorizationResource.TaxFilingCases),
                new(AuthorizationMethod.Update, AuthorizationResource.TaxFilingCases)
            }
        },

        // TAX_EXPERT - Client data access
        {
            UserRole.TaxExpert,
            new List<Permission>
            {
                new(AuthorizationMethod.Read, AuthorizationResource.TaxProfiles), // Assigned clients
                new(AuthorizationMethod.Read, AuthorizationResource.TaxReturns), // Assigned clients
                new(AuthorizationMethod.Update, AuthorizationResource.TaxReturns),
                new(AuthorizationMethod.Read, AuthorizationResource.TaxDocuments),
                new(AuthorizationMethod.Write, AuthorizationResource.TaxDocuments),
                new(AuthorizationMethod.Read, AuthorizationResource.Consultations),
                new(AuthorizationMethod.Write, AuthorizationResource.Consultations)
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
