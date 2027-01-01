using FinalQ.Domain.Entities;
using FinalQ.Domain.Common;

namespace FinalQ.Application.Abstractions;

public interface IPasswordService
{
    string Hash(User user, string password);
    bool Verify(User user, string password);
}
