using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace KepriAPI.Models.Tables{
    public class CreateUserRequest{
        public string Email { get; set; }
        public string Password { get; set; }
    }
    public class CreateCustomerRequest : CreateUserRequest{
        public string Name { get; set; }
    }
    public class CreateInstallerRequest : CreateUserRequest{
        public string CompanyName { get; set; }
        public string RepresentativeName { get; set; }
        public string RegistrationId { get; set; }
    }
}