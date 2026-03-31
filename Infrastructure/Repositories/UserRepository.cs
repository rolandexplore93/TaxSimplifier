using Application.Interfaces;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Domain.Entities;
using Infrastructure.Extensions;
using Infrastructure.Persistence.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly UserManager<ApplicationIdentityUser> _userManager;
    private readonly IMapper _mapper;

    public UserRepository(UserManager<ApplicationIdentityUser> userManager, IMapper mapper)
    {
        _userManager = userManager;
        _mapper = mapper;
    }

    public async Task<User> CreateAsync(User user)
    {
        var identityUser = _mapper.Map<User, ApplicationIdentityUser>(user);

        var result = await _userManager.CreateAsync(identityUser);

        if (result.Succeeded)
            return _mapper.Map<ApplicationIdentityUser, User>(identityUser);

        throw new Exception(result.GetErrorsAsString());
    }

    public async Task<IEnumerable<User>> CreateBulkAsync(IEnumerable<User> users)
    {
        var createdUsers = new List<User>();

        foreach (var user in users)
        {
            var identityUser = _mapper.Map<User, ApplicationIdentityUser>(user);
            var result = await _userManager.CreateAsync(identityUser);

            if (result.Succeeded)
            {
                createdUsers.Add(_mapper.Map<ApplicationIdentityUser, User>(identityUser));
            }
            else
            {
                throw new Exception($"Failed to create user {user.UserName}: {result.GetErrorsAsString()}");
            }
        }

        return createdUsers;
    }

    public async Task DeleteAsync(User user)
    {
        var identityUser = _mapper.Map<User, ApplicationIdentityUser>(user);
        var result = await _userManager.DeleteAsync(identityUser);

        if (!result.Succeeded)
            throw new Exception(result.GetErrorsAsString());
    }

    public async Task DeleteBulkAsync(IEnumerable<User> entities)
    {
        foreach (var entity in entities)
        {
            var identityUser = _mapper.Map<User, ApplicationIdentityUser>(entity);
            var result = await _userManager.DeleteAsync(identityUser);
            if (!result.Succeeded)
                throw new Exception(result.GetErrorsAsString());
        }
    }

    public async Task<IEnumerable<User>> GetAllAsync(Func<User, bool>? filter = null)
    {
        if (filter == null)
            return _userManager.Users.ProjectTo<User>(_mapper.ConfigurationProvider);

        return _userManager.Users
             .Where(model => filter(_mapper.Map<User>(model)))
            .ProjectTo<User>(_mapper.ConfigurationProvider);
    }

    public async Task<User?> GetByIdAsync(Guid id)
    {
        var identityUser = await _userManager.FindByIdAsync(id.ToString());
        return _mapper.Map<ApplicationIdentityUser, User>(identityUser);
    }

    public async Task SaveChanges()
    {
        throw new NotImplementedException();
    }

    public async Task UpdateAsync(User entity)
    {
        var identityUser = _mapper.Map<User, ApplicationIdentityUser>(entity);
        var result = await _userManager.UpdateAsync(identityUser);

        if (!result.Succeeded)
            throw new Exception(result.GetErrorsAsString());
    }

    public async Task UpdateBulkAsync(IEnumerable<User> entities)
    {
        foreach (var entity in entities)
        {
            var identityUser = _mapper.Map<User, ApplicationIdentityUser>(entity);
            var result = await _userManager.UpdateAsync(identityUser);
            if (!result.Succeeded)
                throw new Exception(result.GetErrorsAsString());
        }
    }

    public async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _userManager.Users
            .AnyAsync(u => u.Id == id, cancellationToken);
    }

    public async Task<bool> AnyAsync(Expression<Func<User, bool>> predicate, CancellationToken cancellationToken = default)
    {
        var modelPredicate = ConvertToIdentityUserExpression(predicate);
        return await _userManager.Users
              .AnyAsync(modelPredicate, cancellationToken);
    }

    public async Task<int> CountAsync(Expression<Func<User, bool>>? predicate = null, CancellationToken cancellationToken = default)
    {
        if (predicate == null)
        {
            return await _userManager.Users.CountAsync(cancellationToken);
        }

        var modelPredicate = ConvertToIdentityUserExpression(predicate);
        return await _userManager.Users.CountAsync(modelPredicate, cancellationToken);
    }

    public async Task<User?> FirstOrDefaultAsync(Expression<Func<User, bool>> predicate, CancellationToken cancellationToken = default)
    {
        var modelPredicate = ConvertToIdentityUserExpression(predicate);
        var identityUser = await _userManager.Users
            .FirstOrDefaultAsync(modelPredicate, cancellationToken);
        return identityUser != null ? _mapper.Map<User>(identityUser) : null;
    }

    public Task<User?> FirstOrDefaultTrackedAsync(Expression<Func<User, bool>> predicate, CancellationToken cancellationToken = default)
        => FirstOrDefaultAsync(predicate, cancellationToken);

    public async Task<User?> SingleOrDefaultAsync(Expression<Func<User, bool>> predicate, CancellationToken cancellationToken = default)
    {
        var modelPredicate = ConvertToIdentityUserExpression(predicate);
        var identityUser = await _userManager.Users
            .SingleOrDefaultAsync(modelPredicate, cancellationToken);
        return identityUser != null ? _mapper.Map<User>(identityUser) : null;
    }

    public Task<User?> SingleOrDefaultTrackedAsync(Expression<Func<User, bool>> predicate, CancellationToken cancellationToken = default)
        => SingleOrDefaultAsync(predicate, cancellationToken);

    public async Task<IEnumerable<User>> FindAsync(Expression<Func<User, bool>> predicate, CancellationToken cancellationToken = default)
    {
        var modelPredicate = ConvertToIdentityUserExpression(predicate);
        var identityUsers = await _userManager.Users
            .Where(modelPredicate)
            .ToListAsync(cancellationToken);
        return identityUsers.Select(u => _mapper.Map<User>(u));
    }

    public Task<IEnumerable<User>> FindTrackedAsync(Expression<Func<User, bool>> predicate, CancellationToken cancellationToken = default)
        => FindAsync(predicate, cancellationToken);

    public async Task<IEnumerable<User>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var idList = ids.ToList();
        if (!idList.Any())
        {
            return Enumerable.Empty<User>();
        }

        var identityUsers = await _userManager.Users
            .Where(u => idList.Contains(u.Id))
            .ToListAsync(cancellationToken);

        return identityUsers.Select(u => _mapper.Map<User>(u));
    }

    public async Task DeleteByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var identityUser = await _userManager.FindByIdAsync(id.ToString());
        if (identityUser != null)
        {
            var result = await _userManager.DeleteAsync(identityUser);
            if (!result.Succeeded)
                throw new Exception(result.GetErrorsAsString());
        }
    }

    public async Task DeleteByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var idList = ids.ToList();
        if (!idList.Any())
        {
            return;
        }

        var identityUsers = await _userManager.Users
        .Where(u => idList.Contains(u.Id))
         .ToListAsync(cancellationToken);

        foreach (var identityUser in identityUsers)
        {
            var result = await _userManager.DeleteAsync(identityUser);
            if (!result.Succeeded)
                throw new Exception(result.GetErrorsAsString());
        }
    }

    public async Task<(IEnumerable<User> items, int totalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        Expression<Func<User, bool>>? filter = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<ApplicationIdentityUser> query = _userManager.Users;

        if (filter != null)
        {
            var modelFilter = ConvertToIdentityUserExpression(filter);
            query = query.Where(modelFilter);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var identityUsers = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
       .ToListAsync(cancellationToken);

        var users = identityUsers.Select(u => _mapper.Map<User>(u));

        return (users, totalCount);
    }

    private Expression<Func<ApplicationIdentityUser, bool>> ConvertToIdentityUserExpression(Expression<Func<User, bool>> userExpression)
    {
        var parameter = Expression.Parameter(typeof(ApplicationIdentityUser), userExpression.Parameters[0].Name);
        var visitor = new UserToIdentityUserExpressionConverter(parameter);
        var body = visitor.Visit(userExpression.Body);
        return Expression.Lambda<Func<ApplicationIdentityUser, bool>>(body!, parameter);
    }

    private class UserToIdentityUserExpressionConverter : ExpressionVisitor
    {
        private readonly ParameterExpression _parameter;

        public UserToIdentityUserExpressionConverter(ParameterExpression parameter)
        {
            _parameter = parameter;
        }

        protected override Expression VisitParameter(ParameterExpression node)
        {
            return _parameter;
        }

        protected override Expression VisitMember(MemberExpression node)
        {
            if (node.Member.DeclaringType == typeof(User))
            {
                var targetMember = typeof(ApplicationIdentityUser).GetProperty(node.Member.Name);
                if (targetMember != null)
                {
                    return Expression.Property(Visit(node.Expression)!, targetMember);
                }
            }
            return base.VisitMember(node);
        }
    }
}
