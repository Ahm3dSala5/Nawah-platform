using Nawah.Domain.Entities;
using Nawah.Domain.Common;

namespace Nawah.Application.Abstractions;

public interface IPasswordService
{
    string Hash(User user, string password);
