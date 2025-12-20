using Application.Interfaces;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Domain.Entities;
using Infrastructure.Extensions;
using Infrastructure.Persistence.Models;
using Microsoft.AspNetCore.Identity;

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
}
