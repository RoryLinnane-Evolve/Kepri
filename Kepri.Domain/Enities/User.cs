using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Kepri.Domain.Entities;

public class CreateUserRequest{
    public string Email { get; set; }= default!;
    public string Password { get; set; }= default!;
}
public class CreateCustomerRequest : CreateUserRequest{
    public string Name { get; set; } = default!;
}
public class CreateInstallerRequest : CreateUserRequest{
    public string CompanyName { get; set; } = default!;
    public string RepresentativeName { get; set; } = default!;
    public string RegistrationId { get; set; } = default!;
}
