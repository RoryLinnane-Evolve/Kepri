namespace KepriAPI.Models.Tables.Install;
public  class InstallResponse
    {
        public string Id { get; set; }
        public string InstallerId { get; set; }
        public string CustomerId { get; set; }
        public DateTime? CreatedAt { get; set; }
        public bool Licensed { get; set; }
        public DateTime? ExpiryDate { get; set; }

    }