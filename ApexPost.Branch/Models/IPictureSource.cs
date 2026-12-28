namespace ApexPost.Branch.Models;

/// <summary>Something on a page that can be saved as a PNG. A ViewModel gets it as a command parameter and knows no view.</summary>
public interface IPictureSource
{
    /// <summary>Null when it is not on screen.</summary>
    Task<Stream?> DrawAsync();
}
