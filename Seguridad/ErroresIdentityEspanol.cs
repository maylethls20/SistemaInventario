using Microsoft.AspNetCore.Identity;

namespace SistemaInventario.Seguridad;

// Identity conserva sus códigos de error; solo se traducen las descripciones visibles.
public sealed class ErroresIdentityEspanol : IdentityErrorDescriber
{
    private static IdentityError Error(string codigo, string mensaje) => new() { Code = codigo, Description = mensaje };
    public override IdentityError DefaultError() => Error(nameof(DefaultError), "No fue posible completar la operación.");
    public override IdentityError ConcurrencyFailure() => Error(nameof(ConcurrencyFailure), "El registro cambió. Actualice la página e inténtelo nuevamente.");
    public override IdentityError PasswordMismatch() => Error(nameof(PasswordMismatch), "La contraseña no es correcta.");
    public override IdentityError InvalidToken() => Error(nameof(InvalidToken), "El enlace o código no es válido o ya venció.");
    public override IdentityError RecoveryCodeRedemptionFailed() => Error(nameof(RecoveryCodeRedemptionFailed), "El código de recuperación no es válido.");
    public override IdentityError LoginAlreadyAssociated() => Error(nameof(LoginAlreadyAssociated), "Este inicio de sesión ya está asociado a una cuenta.");
    public override IdentityError InvalidUserName(string? userName) => Error(nameof(InvalidUserName), "El nombre de usuario contiene caracteres no permitidos.");
    public override IdentityError InvalidEmail(string? email) => Error(nameof(InvalidEmail), "Ingrese un correo electrónico válido.");
    public override IdentityError DuplicateUserName(string userName) => Error(nameof(DuplicateUserName), "El nombre de usuario ya está registrado.");
    public override IdentityError DuplicateEmail(string email) => Error(nameof(DuplicateEmail), "El correo electrónico ya está registrado.");
    public override IdentityError InvalidRoleName(string? role) => Error(nameof(InvalidRoleName), "Ingrese un nombre de rol válido.");
    public override IdentityError DuplicateRoleName(string role) => Error(nameof(DuplicateRoleName), "El nombre del rol ya está registrado.");
    public override IdentityError UserAlreadyHasPassword() => Error(nameof(UserAlreadyHasPassword), "La cuenta ya tiene una contraseña.");
    public override IdentityError UserLockoutNotEnabled() => Error(nameof(UserLockoutNotEnabled), "El bloqueo no está habilitado para esta cuenta.");
    public override IdentityError UserAlreadyInRole(string role) => Error(nameof(UserAlreadyInRole), "La cuenta ya tiene asignado ese rol.");
    public override IdentityError UserNotInRole(string role) => Error(nameof(UserNotInRole), "La cuenta no tiene asignado ese rol.");
    public override IdentityError PasswordTooShort(int length) => Error(nameof(PasswordTooShort), $"La contraseña debe tener al menos {length} caracteres.");
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => Error(nameof(PasswordRequiresUniqueChars), $"La contraseña debe tener al menos {uniqueChars} caracteres diferentes.");
    public override IdentityError PasswordRequiresNonAlphanumeric() => Error(nameof(PasswordRequiresNonAlphanumeric), "La contraseña debe incluir al menos un símbolo.");
    public override IdentityError PasswordRequiresDigit() => Error(nameof(PasswordRequiresDigit), "La contraseña debe incluir al menos un número.");
    public override IdentityError PasswordRequiresLower() => Error(nameof(PasswordRequiresLower), "La contraseña debe incluir al menos una letra minúscula.");
    public override IdentityError PasswordRequiresUpper() => Error(nameof(PasswordRequiresUpper), "La contraseña debe incluir al menos una letra mayúscula.");
}
