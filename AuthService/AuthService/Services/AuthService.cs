using AuthService.DTOs;
using AuthService.Models;
using AuthService.Repositories;

namespace AuthService.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly TokenService _tokenService;
        private readonly EmailService _emailService;
        private readonly IConfiguration _config;

        public AuthService(
            IUserRepository userRepository,
            TokenService tokenService,
            EmailService emailService,
            IConfiguration config)
        {
            _userRepository = userRepository;
            _tokenService = tokenService;
            _emailService = emailService;
            _config = config;
        }

        public async Task<string> RegisterAsync(RegisterDto dto)
        {
            // Check if email already exists
            if (await _userRepository.EmailExistsAsync(dto.Email))
                throw new Exception("Email already registered");

            // Generate verification token
            var verificationToken = Guid.NewGuid().ToString();

            // Create new user
            var user = new User
            {
                FullName = dto.FullName,
                Email = dto.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Phone = dto.Phone,
                Role = dto.Role,
                CreatedAt = DateTime.UtcNow,
                IsActive = true,
                IsEmailVerified = false,
                EmailVerificationToken = verificationToken
            };

            await _userRepository.CreateAsync(user);

            // Send verification email
            await _emailService.SendVerificationEmailAsync(
                user.Email, user.FullName, verificationToken);

            return "Registration successful! Please check your email to verify your account.";
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
        {
            // Find user by email
            var user = await _userRepository.GetByEmailAsync(dto.Email);

            if (user == null || !user.IsActive)
                throw new Exception("Invalid email or password");

            // Check email verified
            if (!user.IsEmailVerified)
                throw new Exception("Please verify your email before logging in");

            // Verify password
            if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
                throw new Exception("Invalid email or password");

            // Generate token
            var token = _tokenService.GenerateToken(user);
            var expiryMinutes = int.Parse(_config["JwtSettings:ExpiryInMinutes"]!);

            return new AuthResponseDto
            {
                Token = token,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role,
                ExpiresAt = DateTime.UtcNow.AddMinutes(expiryMinutes)
            };
        }

        public async Task<string> VerifyEmailAsync(string token)
        {
            var user = await _userRepository.GetByVerificationTokenAsync(token);

            if (user == null)
                throw new Exception("Invalid or expired verification token");

            if (user.IsEmailVerified)
                return "Email already verified. Please login.";

            // Mark as verified
            user.IsEmailVerified = true;
            user.EmailVerificationToken = null;

            await _userRepository.UpdateAsync(user);

            return "Email verified successfully! You can now login.";
        }
    }
}