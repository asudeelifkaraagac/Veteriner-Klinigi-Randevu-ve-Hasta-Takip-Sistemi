using VetKlinik.Data;
namespace VetKlinik.Models;

//dış yz kimlik doğrulaması
public class ApiToken
{
	public int Id { get; set; }
	public string UserId { get; set; } = "";
	public ApplicationUser? User { get; set; }
	public string TokenHash { get; set; } = ""; //anahtar saklanır
	public DateTime OlusturmaZamani { get; set; } = DateTime.Now;
}