namespace UserManagementAPI;
public interface IUserRepository
{
    (IEnumerable<User> Items, int TotalCount) GetPage(int page, int pageSize, string? q);
    IEnumerable<User> GetAll(); // still available for small datasets
    User? Get(int id);
    User Add(User user);
    bool Update(int id, User user);
    bool Delete(int id);
}