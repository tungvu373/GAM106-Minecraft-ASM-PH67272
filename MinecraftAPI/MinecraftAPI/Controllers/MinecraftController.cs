using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MinecraftAPI.Data;
using MinecraftAPI.DTO;
using MinecraftAPI.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace MinecraftAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MinecraftController : ControllerBase
    {
        private readonly MinecraftDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly PasswordHasher<Account> _passwordHasher;
        protected ResponseApi _response;

        private static readonly string[] ValidItemKinds =
        {
            "Vũ khí", "Trang phục", "Công cụ", "Vật phẩm đặc biệt", "Phương tiện"
        };

        public MinecraftController(MinecraftDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
            _passwordHasher = new PasswordHasher<Account>();
            _response = new ResponseApi();
        }

        private bool VerifyAccountPassword(Account account, string plainPassword)
        {
            // Hỗ trợ cả mật khẩu đã băm bằng PasswordHasher (PBKDF2) lẫn dữ liệu seed ban đầu
            if (!string.IsNullOrEmpty(account.Password) && account.Password.StartsWith("AQAAAA"))
            {
                var verify = _passwordHasher.VerifyHashedPassword(account, account.Password, plainPassword);
                return verify != PasswordVerificationResult.Failed;
            }
            return account.Password == plainPassword;
        }

        private string GenerateJwtToken(Account account)
        {
            var jwt = _configuration.GetSection("Jwt");
            var key = Encoding.UTF8.GetBytes(jwt["Key"]!);
            var tokenHandler = new JwtSecurityTokenHandler();
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new Claim[]
                {
                    new Claim(ClaimTypes.NameIdentifier, account.UId.ToString()),
                    new Claim(ClaimTypes.Name, account.CharName),
                    new Claim(ClaimTypes.Email, account.Email)
                }),
                Expires = DateTime.UtcNow.AddMinutes(30),
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(key),
                    SecurityAlgorithms.HmacSha256Signature),
                Issuer = jwt["Issuer"],
                Audience = jwt["Audience"]
            };
            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        /// <summary>
        /// Kiểm tra trạng thái máy chủ API và kết nối cơ sở dữ liệu SQL Server (Y4)
        /// </summary>
        [HttpGet("health")]
        public async Task<IActionResult> Health()
        {
            var canConnect = await _context.Database.CanConnectAsync();
            if (!canConnect)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    status = "unavailable",
                    database = "error"
                });
            }

            return Ok(new
            {
                status = "ok",
                database = "ok",
                accounts = await _context.Accounts.CountAsync(),
                items = await _context.Items.CountAsync(),
                resources = await _context.Resources.CountAsync(),
                transactions = await _context.Transactions.CountAsync()
            });
        }

        /// <summary>
        /// Đăng nhập tài khoản người chơi Minecraft và nhận JWT Token (Slide 5)
        /// </summary>
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDTO loginDTO)
        {
            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Email == loginDTO.Email);

            if (account == null || !VerifyAccountPassword(account, loginDTO.Password))
            {
                _response.IsSuccess = false;
                _response.Notification = "Sai email hoặc mật khẩu";
                _response.Data = null;
                return Unauthorized(_response);
            }

            var token = GenerateJwtToken(account);
            _response.IsSuccess = true;
            _response.Notification = "Đăng nhập thành công";
            _response.Data = new
            {
                token = token,
                uId = account.UId,
                email = account.Email,
                charName = account.CharName
            };
            return Ok(_response);
        }

        /// <summary>
        /// Y3.1 - Lấy thông tin tất cả các loại tài nguyên trong game
        /// </summary>
        [HttpGet("resources")]
        public async Task<IActionResult> GetAllResources()
        {
            try
            {
                var resources = await _context.Resources
                    .OrderBy(r => r.RId)
                    .Select(r => new
                    {
                        r.RId,
                        r.RName,
                        r.RImg
                    })
                    .ToListAsync();

                _response.IsSuccess = true;
                _response.Notification = "Lấy danh sách tài nguyên thành công";
                _response.Data = resources;
                return Ok(_response);
            }
            catch (Exception ex)
            {
                _response.IsSuccess = false;
                _response.Notification = "Lỗi";
                _response.Data = ex.Message;
                return BadRequest(_response);
            }
        }

        /// <summary>
        /// Y3.2 - Lấy thông tin tất cả người chơi theo từng chế độ chơi (ví dụ: Sinh tồn)
        /// </summary>
        [HttpGet("players-by-mode/{modeName}")]
        public async Task<IActionResult> GetPlayersByMode(string modeName)
        {
            try
            {
                var mode = await _context.Modes
                    .FirstOrDefaultAsync(m => m.MName == modeName);

                if (mode == null)
                {
                    _response.IsSuccess = false;
                    _response.Notification = $"Không tìm thấy chế độ chơi '{modeName}'";
                    _response.Data = null;
                    return NotFound(_response);
                }

                var plays = await _context.Plays
                    .Include(p => p.UIdNavigation)
                    .Include(p => p.MIdNavigation)
                    .Where(p => p.MId == mode.MId)
                    .ToListAsync();

                var players = plays
                    .GroupBy(p => new { p.UIdNavigation.UId, p.UIdNavigation.CharName, p.UIdNavigation.Email })
                    .Select(g => new
                    {
                        g.Key.UId,
                        g.Key.CharName,
                        g.Key.Email,
                        ModeName = mode.MName,
                        Worlds = g.Select(p => new
                        {
                            p.PId,
                            p.WorldName,
                            p.Exp,
                            p.Hunger,
                            p.Health,
                            p.Time
                        }).ToList()
                    })
                    .ToList();

                _response.IsSuccess = true;
                _response.Notification = $"Lấy danh sách người chơi chế độ '{mode.MName}' thành công";
                _response.Data = players;
                return Ok(_response);
            }
            catch (Exception ex)
            {
                _response.IsSuccess = false;
                _response.Notification = "Lỗi";
                _response.Data = ex.Message;
                return BadRequest(_response);
            }
        }

        /// <summary>
        /// Y3.3 - Lấy tất cả các vũ khí có giá trị trên 100 điểm kinh nghiệm
        /// </summary>
        [HttpGet("weapons-over-100")]
        public async Task<IActionResult> GetWeaponsOver100Exp()
        {
            try
            {
                var weapons = await _context.Items
                    .Where(i => i.IKind == "Vũ khí" && i.IPrice > 100)
                    .OrderByDescending(i => i.IPrice)
                    .Select(i => new
                    {
                        i.IId,
                        i.IName,
                        i.IImg,
                        i.IPrice,
                        i.IKind
                    })
                    .ToListAsync();

                _response.IsSuccess = true;
                _response.Notification = "Lấy danh sách vũ khí có giá trên 100 điểm kinh nghiệm thành công";
                _response.Data = weapons;
                return Ok(_response);
            }
            catch (Exception ex)
            {
                _response.IsSuccess = false;
                _response.Notification = "Lỗi";
                _response.Data = ex.Message;
                return BadRequest(_response);
            }
        }

        /// <summary>
        /// Y3.4 - Lấy thông tin các item mà người chơi (userId) có thể mua với số điểm kinh nghiệm tích lũy hiện tại (tùy chọn lọc theo playId)
        /// </summary>
        [HttpGet("affordable-items/{userId}")]
        public async Task<IActionResult> GetAffordableItems(int userId, [FromQuery] int? playId = null)
        {
            try
            {
                var account = await _context.Accounts.FindAsync(userId);
                if (account == null)
                {
                    _response.IsSuccess = false;
                    _response.Notification = $"Không tìm thấy người chơi có uId = {userId}";
                    _response.Data = null;
                    return NotFound(_response);
                }

                var playQuery = _context.Plays
                    .Include(p => p.MIdNavigation)
                    .Where(p => p.UId == userId);

                if (playId.HasValue)
                {
                    playQuery = playQuery.Where(p => p.PId == playId.Value);
                }

                var plays = await playQuery
                    .OrderByDescending(p => p.Exp)
                    .ToListAsync();

                if (plays.Count == 0)
                {
                    _response.IsSuccess = false;
                    _response.Notification = playId.HasValue
                        ? $"Không tìm thấy phiên chơi pId = {playId} thuộc người chơi uId = {userId}"
                        : $"Người chơi '{account.CharName}' chưa có phiên chơi nào";
                    _response.Data = null;
                    return NotFound(_response);
                }

                var allItems = await _context.Items
                    .OrderBy(i => i.IPrice)
                    .Select(i => new
                    {
                        i.IId,
                        i.IName,
                        i.IImg,
                        i.IPrice,
                        i.IKind
                    })
                    .ToListAsync();

                var selectedPlay = plays.First();
                var worldsResult = plays.Select(p => new
                {
                    p.PId,
                    ModeName = p.MIdNavigation.MName,
                    p.WorldName,
                    CurrentExp = p.Exp,
                    AffordableItemsCount = allItems.Count(i => i.IPrice <= p.Exp),
                    AffordableItems = allItems.Where(i => i.IPrice <= p.Exp).ToList()
                }).ToList();

                _response.IsSuccess = true;
                _response.Notification = $"Lấy danh sách item mà '{account.CharName}' có thể mua thành công";
                _response.Data = new
                {
                    account.UId,
                    account.CharName,
                    account.Email,
                    SelectedPlayId = selectedPlay.PId,
                    CurrentExp = selectedPlay.Exp,
                    AffordableItems = allItems.Where(i => i.IPrice <= selectedPlay.Exp).ToList(),
                    ByWorlds = worldsResult
                };
                return Ok(_response);
            }
            catch (Exception ex)
            {
                _response.IsSuccess = false;
                _response.Notification = "Lỗi";
                _response.Data = ex.Message;
                return BadRequest(_response);
            }
        }

        /// <summary>
        /// Y3.5 - Lấy thông tin các item có tên chứa từ 'kim cương' và có giá trị dưới 500 điểm kinh nghiệm
        /// </summary>
        [HttpGet("diamond-items-under-500")]
        public async Task<IActionResult> GetDiamondItemsUnder500()
        {
            try
            {
                var items = await _context.Items
                    .Where(i => i.IName.Contains("kim cương") && i.IPrice < 500)
                    .OrderBy(i => i.IPrice)
                    .Select(i => new
                    {
                        i.IId,
                        i.IName,
                        i.IImg,
                        i.IPrice,
                        i.IKind
                    })
                    .ToListAsync();

                _response.IsSuccess = true;
                _response.Notification = "Lấy danh sách item chứa 'kim cương' dưới 500 điểm kinh nghiệm thành công";
                _response.Data = items;
                return Ok(_response);
            }
            catch (Exception ex)
            {
                _response.IsSuccess = false;
                _response.Notification = "Lỗi";
                _response.Data = ex.Message;
                return BadRequest(_response);
            }
        }

        /// <summary>
        /// Y3.6 - Lấy thông tin tất cả các giao dịch mua item và phương tiện của một người chơi cụ thể (userId), sắp xếp theo thứ tự thời gian
        /// </summary>
        [HttpGet("transactions/{userId}")]
        public async Task<IActionResult> GetTransactionsByPlayer(int userId)
        {
            try
            {
                var account = await _context.Accounts.FindAsync(userId);
                if (account == null)
                {
                    _response.IsSuccess = false;
                    _response.Notification = $"Không tìm thấy người chơi có uId = {userId}";
                    _response.Data = null;
                    return NotFound(_response);
                }

                var transactions = await _context.Transactions
                    .Include(t => t.IIdNavigation)
                    .Include(t => t.PIdNavigation)
                    .Where(t => t.PIdNavigation.UId == userId)
                    .OrderBy(t => t.Time)
                    .ThenBy(t => t.TId)
                    .Select(t => new
                    {
                        t.TId,
                        t.Time,
                        t.Value,
                        t.PId,
                        WorldName = t.PIdNavigation.WorldName,
                        t.IId,
                        ItemName = t.IIdNavigation.IName,
                        ItemKind = t.IIdNavigation.IKind,
                        ItemImg = t.IIdNavigation.IImg
                    })
                    .ToListAsync();

                _response.IsSuccess = true;
                _response.Notification = $"Lấy lịch sử giao dịch của người chơi '{account.CharName}' thành công";
                _response.Data = new
                {
                    account.UId,
                    account.CharName,
                    account.Email,
                    TotalTransactions = transactions.Count,
                    Transactions = transactions
                };
                return Ok(_response);
            }
            catch (Exception ex)
            {
                _response.IsSuccess = false;
                _response.Notification = "Lỗi";
                _response.Data = ex.Message;
                return BadRequest(_response);
            }
        }

        /// <summary>
        /// Lấy chi tiết một item theo mã iId (hỗ trợ REST Location header cho Y3.7)
        /// </summary>
        [HttpGet("items/{id}")]
        public async Task<IActionResult> GetItemById(int id)
        {
            var item = await _context.Items
                .Where(i => i.IId == id)
                .Select(i => new
                {
                    i.IId,
                    i.IName,
                    i.IImg,
                    i.IPrice,
                    i.IKind
                })
                .FirstOrDefaultAsync();

            if (item == null)
            {
                _response.IsSuccess = false;
                _response.Notification = $"Không tìm thấy item có iId = {id}";
                _response.Data = null;
                return NotFound(_response);
            }

            _response.IsSuccess = true;
            _response.Notification = "Lấy thông tin item thành công";
            _response.Data = item;
            return Ok(_response);
        }

        /// <summary>
        /// Y3.7 - Thêm thông tin của một item mới vào cửa hàng
        /// </summary>
        [HttpPost("items")]
        public async Task<IActionResult> AddItem([FromBody] ItemCreateDTO dto)
        {
            try
            {
                var kind = dto.IKind.Trim();
                if (!ValidItemKinds.Contains(kind))
                {
                    _response.IsSuccess = false;
                    _response.Notification = "Loại item (iKind) phải thuộc: Vũ khí, Trang phục, Công cụ, Vật phẩm đặc biệt, Phương tiện";
                    _response.Data = null;
                    return BadRequest(_response);
                }

                var name = dto.IName.Trim();
                var exists = await _context.Items.AnyAsync(i => i.IName == name);
                if (exists)
                {
                    _response.IsSuccess = false;
                    _response.Notification = $"Item '{name}' đã tồn tại trong cửa hàng";
                    _response.Data = null;
                    return Conflict(_response);
                }

                var newItem = new Item
                {
                    IName = name,
                    IImg = dto.IImg?.Trim(),
                    IPrice = dto.IPrice,
                    IKind = kind
                };

                await _context.Items.AddAsync(newItem);
                await _context.SaveChangesAsync();

                _response.IsSuccess = true;
                _response.Notification = "Thêm item mới thành công";
                _response.Data = new
                {
                    newItem.IId,
                    newItem.IName,
                    newItem.IImg,
                    newItem.IPrice,
                    newItem.IKind
                };
                return CreatedAtAction(nameof(GetItemById), new { id = newItem.IId }, _response);
            }
            catch (Exception ex)
            {
                _response.IsSuccess = false;
                _response.Notification = "Lỗi";
                _response.Data = ex.Message;
                return BadRequest(_response);
            }
        }

        /// <summary>
        /// Y3.8 - Cập nhật mật khẩu của người chơi (xác thực mật khẩu cũ và lưu bản băm PasswordHasher)
        /// </summary>
        [HttpPut("players/{userId}/password")]
        public async Task<IActionResult> UpdatePassword(int userId, [FromBody] UpdatePasswordDTO dto)
        {
            try
            {
                var account = await _context.Accounts.FindAsync(userId);
                if (account == null)
                {
                    _response.IsSuccess = false;
                    _response.Notification = $"Không tìm thấy người chơi có uId = {userId}";
                    _response.Data = null;
                    return NotFound(_response);
                }

                if (!VerifyAccountPassword(account, dto.OldPassword))
                {
                    _response.IsSuccess = false;
                    _response.Notification = "Mật khẩu hiện tại không chính xác";
                    _response.Data = null;
                    return BadRequest(_response);
                }

                // Lưu bản băm PBKDF2 an toàn bằng PasswordHasher (theo kiến thức Lab 4)
                account.Password = _passwordHasher.HashPassword(account, dto.NewPassword);
                await _context.SaveChangesAsync();

                _response.IsSuccess = true;
                _response.Notification = "Cập nhật mật khẩu thành công (đã mã hóa PasswordHasher)";
                _response.Data = new
                {
                    account.UId,
                    account.Email,
                    account.CharName
                };
                return Ok(_response);
            }
            catch (Exception ex)
            {
                _response.IsSuccess = false;
                _response.Notification = "Lỗi";
                _response.Data = ex.Message;
                return BadRequest(_response);
            }
        }

        /// <summary>
        /// Y3.9 - Lấy danh sách các item được mua nhiều nhất (xử lý cả trường hợp đồng hạng và bảng xếp hạng đầy đủ)
        /// </summary>
        [HttpGet("top-purchased-items")]
        public async Task<IActionResult> GetMostPurchasedItems()
        {
            try
            {
                var ranking = await _context.Transactions
                    .GroupBy(t => new
                    {
                        t.IId,
                        t.IIdNavigation.IName,
                        t.IIdNavigation.IKind,
                        t.IIdNavigation.IPrice,
                        t.IIdNavigation.IImg
                    })
                    .Select(g => new
                    {
                        g.Key.IId,
                        g.Key.IName,
                        g.Key.IKind,
                        g.Key.IPrice,
                        g.Key.IImg,
                        PurchaseCount = g.Count(),
                        TotalExpSpent = g.Sum(x => x.Value)
                    })
                    .OrderByDescending(x => x.PurchaseCount)
                    .ThenByDescending(x => x.TotalExpSpent)
                    .ToListAsync();

                var maxPurchaseCount = ranking.FirstOrDefault()?.PurchaseCount ?? 0;
                var mostPurchasedItems = ranking
                    .Where(x => x.PurchaseCount == maxPurchaseCount)
                    .ToList();

                _response.IsSuccess = true;
                _response.Notification = "Lấy danh sách các item được mua nhiều nhất thành công";
                _response.Data = new
                {
                    MaxPurchaseCount = maxPurchaseCount,
                    MostPurchasedItems = mostPurchasedItems,
                    Ranking = ranking
                };
                return Ok(_response);
            }
            catch (Exception ex)
            {
                _response.IsSuccess = false;
                _response.Notification = "Lỗi";
                _response.Data = ex.Message;
                return BadRequest(_response);
            }
        }

        /// <summary>
        /// Y3.10 - Lấy danh sách tất cả người chơi và số lần họ đã mua hàng (bao gồm cả người chơi mua 0 lần)
        /// </summary>
        [HttpGet("players-purchase-count")]
        public async Task<IActionResult> GetAllPlayersPurchaseCount()
        {
            try
            {
                var result = await _context.Accounts
                    .Select(a => new
                    {
                        a.UId,
                        a.CharName,
                        a.Email,
                        PurchaseCount = a.Plays.SelectMany(p => p.Transactions).Count(),
                        TotalExpSpent = a.Plays.SelectMany(p => p.Transactions).Sum(t => (int?)t.Value) ?? 0
                    })
                    .OrderByDescending(x => x.PurchaseCount)
                    .ThenBy(x => x.UId)
                    .ToListAsync();

                _response.IsSuccess = true;
                _response.Notification = "Lấy danh sách tất cả người chơi và số lần mua hàng thành công";
                _response.Data = result;
                return Ok(_response);
            }
            catch (Exception ex)
            {
                _response.IsSuccess = false;
                _response.Notification = "Lỗi";
                _response.Data = ex.Message;
                return BadRequest(_response);
            }
        }

        /// <summary>
        /// Thực hiện giao dịch mua 1 item hoặc phương tiện (trừ EXP, cộng kho đồ, lưu Transactions trong Transaction DB - yêu cầu JWT Bearer)
        /// </summary>
        [HttpPost("buy")]
        [Authorize]
        public async Task<IActionResult> BuyItem([FromBody] BuyItemDTO dto)
        {
            await using var dbTx = await _context.Database.BeginTransactionAsync();
            try
            {
                var play = await _context.Plays.FindAsync(dto.PlayId);
                if (play == null)
                {
                    _response.IsSuccess = false;
                    _response.Notification = "Không tìm thấy phiên chơi";
                    return NotFound(_response);
                }

                var item = await _context.Items.FindAsync(dto.ItemId);
                if (item == null)
                {
                    _response.IsSuccess = false;
                    _response.Notification = "Không tìm thấy item";
                    return NotFound(_response);
                }

                if (play.Exp < item.IPrice)
                {
                    _response.IsSuccess = false;
                    _response.Notification = $"Không đủ điểm kinh nghiệm (hiện có {play.Exp}, cần {item.IPrice})";
                    return BadRequest(_response);
                }

                play.Exp -= item.IPrice;

                var inv = await _context.Inventories
                    .FirstOrDefaultAsync(i => i.PId == play.PId && i.IId == item.IId);
                if (inv == null)
                {
                    _context.Inventories.Add(new Inventory
                    {
                        PId = play.PId,
                        IId = item.IId,
                        Quantity = 1
                    });
                }
                else
                {
                    inv.Quantity += 1;
                }

                var tx = new Transaction
                {
                    PId = play.PId,
                    IId = item.IId,
                    Time = DateTime.Now,
                    Value = item.IPrice
                };
                _context.Transactions.Add(tx);

                await _context.SaveChangesAsync();
                await dbTx.CommitAsync();

                _response.IsSuccess = true;
                _response.Notification = $"Mua '{item.IName}' thành công";
                _response.Data = new
                {
                    tx.TId,
                    play.PId,
                    RemainingExp = play.Exp,
                    item.IId,
                    item.IName,
                    tx.Value,
                    tx.Time
                };
                return Ok(_response);
            }
            catch (Exception ex)
            {
                await dbTx.RollbackAsync();
                _response.IsSuccess = false;
                _response.Notification = "Lỗi";
                _response.Data = ex.Message;
                return BadRequest(_response);
            }
        }
    }
}
