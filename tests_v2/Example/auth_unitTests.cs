using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Mobypark_api_v2;
using Mobypark_api_v2.Models;
using Mobypark_api_v2.Models.Enums;
using Mobypark_api_v2.Data;
using Microsoft.Data.Sqlite;

namespace Example
{
    public class BcryptPasswordHasherTests
    {
        private readonly IPasswordHasher _hasher = new BcryptPasswordHasher();

        [Fact]
        public void Hash_And_Verify_Succeeds_For_Correct_Password()
        {
            try
            {
                var password = "S3cur3-P@ss";
                var hash = _hasher.Hash(password);

                Assert.False(string.IsNullOrWhiteSpace(hash));
                Assert.True(_hasher.Verify(password, hash));
                Console.WriteLine("PASSED: Hash_And_Verify_Succeeds_For_Correct_Password");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"FAILED: Hash_And_Verify_Succeeds_For_Correct_Password - {ex.Message}");
                throw;
            }
        }

        [Fact]
        public void Verify_Fails_For_Wrong_Password()
        {
            try
            {
                var hash = _hasher.Hash("original");
                Assert.False(_hasher.Verify("different", hash));
                Console.WriteLine("PASSED: Verify_Fails_For_Wrong_Password");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"FAILED: Verify_Fails_For_Wrong_Password - {ex.Message}");
                throw;
            }
        }

        [Fact]
        public void Hash_Is_Salted_And_Differs_For_Same_Input()
        {
            try
            {
                var p = "repeatable";
                var h1 = _hasher.Hash(p);
                var h2 = _hasher.Hash(p);
                Assert.NotEqual(h1, h2);
                Assert.True(_hasher.Verify(p, h1));
                Assert.True(_hasher.Verify(p, h2));
                Console.WriteLine("PASSED: Hash_Is_Salted_And_Differs_For_Same_Input");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"FAILED: Hash_Is_Salted_And_Differs_For_Same_Input - {ex.Message}");
                throw;
            }
        }
    }
    
    public class EfUserStoreTests
    {
        [Fact]
        public async Task Add_User_Persists_To_Database()
        {
            var dbPath = Path.Combine(Path.GetTempPath(), $"mobypark_test_users_{Guid.NewGuid():N}.db");
            try
            {
                try
                {
                    var options = new DbContextOptionsBuilder<AppDbContext>()
                        .UseSqlite($"Data Source={dbPath}")
                        .Options;

                    await using (var db = new AppDbContext(options))
                    {
                        await db.Database.EnsureDeletedAsync();
                        await db.Database.EnsureCreatedAsync();

                        var store = new UserStore(db);
                        var user = new User
                        {
                            Username = "unituser",
                            Email = "unituser@example.com",
                            Password = "hashed",
                            Role = (Role)2
                        };

                        await store.AddAsync(user);
                        var exists = await db.Users.AsNoTracking().AnyAsync(u => u.Username == "unituser");
                        Assert.True(exists);
                        Console.WriteLine("PASSED: Add_User_Persists_To_Database");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"FAILED: Add_User_Persists_To_Database - {ex.Message}");
                    throw;
                }
            }
            finally
            {
                // Ensure all SQLite pooled connections are closed before deleting the file (Windows file lock)
                SqliteConnection.ClearAllPools();
                if (File.Exists(dbPath)) File.Delete(dbPath);
            }
        }
    }

    public class EfSessionStoreTests
    {
        [Fact]
        public async Task Add_Session_Persists_To_Database_And_Is_Valid()
        {
            var dbPath = Path.Combine(Path.GetTempPath(), $"mobypark_test_sessions_{Guid.NewGuid():N}.db");
            try
            {
                try
                {
                    var options = new DbContextOptionsBuilder<AppDbContext>()
                        .UseSqlite($"Data Source={dbPath}")
                        .Options;

                    await using (var db = new AppDbContext(options))
                    {
                        await db.Database.EnsureDeletedAsync();
                        await db.Database.EnsureCreatedAsync();

                        var sessions = new SessionStore(db);

                        var token = Guid.NewGuid().ToString("N");
                        var session = new Session
                        {
                            Token = token,
                            Username = "unituser",
                            Role = "USER",
                            Name = "unituser",
                            DateTimeExp = DateTime.UtcNow.AddMinutes(10)
                        };

                        await sessions.AddAsync(session);

                        var inDb = await db.Sessions.AsNoTracking().FirstOrDefaultAsync(s => s.Token == token);
                        Assert.NotNull(inDb);
                        Assert.Equal("unituser", inDb!.Username);

                        var valid = await sessions.IsValidAsync(token);
                        Assert.True(valid);
                        Console.WriteLine("PASSED: Add_Session_Persists_To_Database_And_Is_Valid");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"FAILED: Add_Session_Persists_To_Database_And_Is_Valid - {ex.Message}");
                    throw;
                }
            }
            finally
            {
                SqliteConnection.ClearAllPools();
                if (File.Exists(dbPath)) File.Delete(dbPath);
            }
        }

        [Fact]
        public async Task UpdateUsername_Updates_Session_Record()
        {
            var dbPath = Path.Combine(Path.GetTempPath(), $"mobypark_test_sessions_{Guid.NewGuid():N}.db");
            try
            {
                var options = new DbContextOptionsBuilder<AppDbContext>()
                    .UseSqlite($"Data Source={dbPath}")
                    .Options;

                await using (var db = new AppDbContext(options))
                {
                    await db.Database.EnsureDeletedAsync();
                    await db.Database.EnsureCreatedAsync();

                    var sessions = new SessionStore(db);
                    var token = Guid.NewGuid().ToString("N");
                    await sessions.AddAsync(new Session
                    {
                        Token = token,
                        Username = "oldname",
                        Role = "USER",
                        Name = "oldname",
                        DateTimeExp = DateTime.UtcNow.AddMinutes(5)
                    });

                    await sessions.UpdateUsernameAsync(token, "newname");

                    var updated = await db.Sessions.AsNoTracking().FirstOrDefaultAsync(s => s.Token == token);
                    Assert.NotNull(updated);
                    Assert.Equal("newname", updated!.Username);
                    Console.WriteLine("PASSED: UpdateUsername_Updates_Session_Record");
                }
            }
            finally
            {
                SqliteConnection.ClearAllPools();
                if (File.Exists(dbPath)) File.Delete(dbPath);
            }
        }
    }
}
