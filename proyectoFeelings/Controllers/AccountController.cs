using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using proyectoFeelings.Data;
using proyectoFeelings.Models;
using proyectoFeelings.ViewModels;

namespace proyectoFeelings.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;
        private readonly SignInManager<User> signInManager;
        private readonly UserManager<User> userManager;
        private readonly RoleManager<IdentityRole> roleManager;
        public AccountController(SignInManager<User> signInManager, UserManager<User> userManager, RoleManager<IdentityRole> roleManager, AppDbContext context)
        {

            this._context = context;
            this.signInManager = signInManager;
            this.userManager = userManager;
            this.roleManager = roleManager;
        }
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken] //Falsificación de Peticiones entre Sitios

        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) //aqui valida si el modelo NO es valido y entra al if
            {
                return View(model);
            }
               var user = await userManager.FindByEmailAsync(model.Email); //le dice al usermanager que busque a un user por medio del correo y lo guarda en la variable user
               if (user == null)
               {
                   return NotFound();
               }
               if (!user.Status) // check si el status NO es true y devuelve la vista del inactive user
               {
                   return RedirectToAction("InactiveUser");
               }
            var result = await signInManager.PasswordSignInAsync(model.Email, model.Password, false, lockoutOnFailure: false); // crea la variable user y verifica que los variables matcheen con lo que ingresamos y entra o no al if
            if (result.Succeeded)
            {
                var record = new Record
                {
                    Email = model.Email,
                    DateTime = DateTime.Now,
                    Active = false,
                    Type = 8,
                    Comment = $"Inicio de sesion por {model.Email}",
                };
                _context.Record.Add(record);
                await _context.SaveChangesAsync();
                return RedirectToAction("Index", "Home"); // que si se hizo el login correctamente redirige al controlador de home
            }
            ModelState.AddModelError(string.Empty, "Error al iniciar sesion");// si no se hace el login correctamente manda un error
            return View(model);
        }


        [HttpPost]
        [ValidateAntiForgeryToken] //valida que el token de seguridad sea valido y no se pueda hacer un ataque de tipo CSRF

        public async Task<IActionResult> Logout()
        {
            await signInManager.SignOutAsync();
            return RedirectToAction("Login", "Account");
        }
        
        [HttpGet]
        public IActionResult UserList()
        {
            var users = _context.Users
        .Select(u => new UserViewModel
        {
            Id = u.Id,
            FullName = u.FullName,
            Email = u.Email,
            PhoneNumber = u.PhoneNumber,
            Status = u.Status,
            AdminAccess = u.AdminAccess,
            StoreId = (int)u.StoreID,
            StoreName = u.Store.StoreName // Assuming you have a navigation property to Store in your User model

        })
        .ToList();

            return View(users);

        }


        [HttpGet]
        // get: account/edituser/<userId>
        public async Task<IActionResult> EditUser(String Id)
        {
            if (Id == null)
            {
                return NotFound();
            }
            var user = await _context.Users.FindAsync(Id);
            if (user == null)
            {
                return NotFound();

            }
          


            var model = new UserViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                AdminAccess = user.AdminAccess,
                Status = user.Status,
                StoreId = (int)user.StoreID,
                // Add any other properties your ViewModel contains
            };

            model.Stores = _context.Store
          
                  .Select(s => new SelectListItem
                  {
                      Value = s.StoreID.ToString(),
                      Text = s.StoreName
                  })
                  .ToList();

            return View(model);
        }
        // post: account/edituser/<userId>

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(UserViewModel model)
        {
        
            var user = await userManager.FindByIdAsync(model.Id);
            var OldFullName = user.FullName;
            var OldEmail = user.Email;
            var OldAdminAccess = user.AdminAccess;
            var OldStoreId = user.StoreID;
            var OldUserPhoneNumber = user.PhoneNumber;
            var OldStatus = user.Status;
            if (user == null)
            {
                Console.WriteLine("Usuario no encontrado");
                return NotFound();

            }

            user.FullName = model.FullName;
            user.Email = model.Email;
            user.UserName = model.Email; // si el username es un correo
            user.AdminAccess = model.AdminAccess;
            user.StoreID = model.StoreId;
            user.Status = model.Status;
            user.PhoneNumber = model.PhoneNumber;


            var result = await userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                Console.WriteLine("Usuario actualizado correctamente");
                var currentRole = (await userManager.GetRolesAsync(user))
                    .FirstOrDefault();
                //   Console.WriteLine($"Rol actual del usuario: {currentRole}");

                if (model.AdminAccess == true)
                {
                    if (!string.IsNullOrEmpty(currentRole))
                    {
                        await userManager.RemoveFromRoleAsync(user, currentRole);
                    }

                    await userManager.AddToRoleAsync(user, "Admin");

                }
                else
                {
                    if (!string.IsNullOrEmpty(currentRole))
                    {
                        await userManager.RemoveFromRoleAsync(user, currentRole);
                    }
                    await userManager.AddToRoleAsync(user, "User");
                }
                var currentUser = await userManager.GetUserAsync(User);
                var record2 = new Record
                {
                    FullName = OldFullName,
                    NewFullName = model.FullName,
                    Email = OldEmail,
                    NewEmail = model.Email,
                    AdminAccess = OldAdminAccess,
                    NewAdminAccess = model.AdminAccess,
                    UserStoreId = OldStoreId,
                    CurrentStoreID = (int)OldStoreId,
                    NewUserStoreId = model.StoreId,
                    UserPhoneNumber = OldUserPhoneNumber,
                    NewUserPhoneNumber = model.PhoneNumber,
                    Status = OldStatus,
                    NewStatus = model.Status,
                    DateTime = DateTime.Now,
                    Author = currentUser.FullName,
                    Active = false,
                    Type = 4,
                    Comment = $"Se editó el usuario {model.Email}"
                };
                _context.Record.Add(record2);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(UserList));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }
            Console.WriteLine("Error al actualizar el usuario");
            return View(model);


        }
        // get: account/createuser
        public async Task<IActionResult> CreateUser()
        {
            var model = new UserViewModel();

            model.Stores = await _context.Store
                .Select(s => new SelectListItem
                {
                    Value = s.StoreID.ToString(),
                    Text = s.StoreName
                })
                .ToListAsync();

            return View(model);
        }
        // post: account/createuser

        [HttpPost]
        public async Task<IActionResult> CreateUser(UserViewModel model)
        {
            if (await userManager.FindByEmailAsync(model.Email) == null)
            {
                var user = new User
                {
                    UserName = model.Email,
                    Email = model.Email,
                    FullName = model.FullName,
                    AdminAccess = model.AdminAccess,
                    StoreID = model.StoreId,
                    PhoneNumber = model.PhoneNumber,
                    Status = model.Status,

                };

                var result = await userManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    if (model.AdminAccess)
                    {
                        await userManager.AddToRoleAsync(user, "Admin");
                    }
                    else
                    {
                        await userManager.AddToRoleAsync(user, "User");
                    }
                    var currentUser = await userManager.GetUserAsync(User);

                    var record2 = new Record
                    {
                        FullName = model.Email,
                        Email = model.Email,
                        AdminAccess = model.AdminAccess,
                        UserStoreId = model.StoreId,
                        CurrentStoreID = model.StoreId,
                        UserPhoneNumber = model.PhoneNumber,
                        Status = model.Status,
                        DateTime = DateTime.Now,
                        Active = false,
                        Author = currentUser.FullName,
                        Type = 4,
                        Comment = $"Se creo el usuario {model.Email}"
                    };
                    _context.Record.Add(record2);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Usuario creado correctamente";
                    return RedirectToAction(nameof(UserList));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                ViewBag.Stores = await _context.Store.ToListAsync();
                TempData["ErrorMessage"] = "Error al crear el usuario";

                return RedirectToAction(nameof(UserList));


            }
            else
            {

                TempData["ErrorMessage"] = "Error al crear el usuario, el correo ya existe";
                return RedirectToAction(nameof(UserList));

            }
        }
        [HttpGet]
        public IActionResult InactiveUser()
        {
            return View();
        }

       
        
        [HttpPost]
        public async Task<IActionResult> ChangePassword(UserViewModel model)
        {
            var user = await userManager.FindByIdAsync(model.Id);

            if (user == null)
            {
                return NotFound();
            }

            var token = await userManager.GeneratePasswordResetTokenAsync(user);

            var result = await userManager.ResetPasswordAsync(user, token, model.NewPassword);

            if (result.Succeeded)
            {
                var currentUser = await userManager.GetUserAsync(User);

                var record2 = new Record
                {
                    FullName = model.Email,
                    Email = model.Email,
                    UserStoreId = (int)user.StoreID,
                    CurrentStoreID = (int)user.StoreID,
                    Status = false,
                    DateTime = DateTime.Now,
                    Active = false,
                    Author = currentUser.FullName,
                    Type = 4,
                    Comment = $"Se cambio la contraseña de {model.Email}"
                };
                _context.Record.Add(record2);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Contraseña editada correctamente";
                return RedirectToAction(nameof(UserList));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }
            model.Email = user.Email;
            return View();
        }
        [HttpGet]

        public async Task<IActionResult> ChangePassword(String id)
        {
            var user = await userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound();
            }

            var model = new UserViewModel
            {
                Id = user.Id,
                Email = user.Email
            };

            return View(model);
        }

    }
}



