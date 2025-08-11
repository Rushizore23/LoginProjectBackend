using PageLoginWeb.Models;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;

namespace PageLoginWeb.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [EnableCors("AllowAngularApp")]
    public class UserController : ControllerBase
    {
        private readonly IConfiguration _config;

        public UserController(IConfiguration config)
        {
            _config = config;
        }

        // ✅ Create User API
        [HttpPost("CreateUser")]
        public IActionResult Create(User user)
        {
            var connString = _config.GetConnectionString("MyDBConnection");

            using (SqlConnection conn = new SqlConnection(connString))
            {
                string query = "INSERT INTO Users (Name, NID, Password) VALUES (@Name, @NID, @Password)";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Name", user.Name);
                    cmd.Parameters.AddWithValue("@NID", user.NID);
                    cmd.Parameters.AddWithValue("@Password", user.Password);

                    conn.Open();
                    int rowsAffected = cmd.ExecuteNonQuery();
                    conn.Close();

                    if (rowsAffected > 0)
                        return Ok(new { message = "User created successfully" });
                    else
                        return BadRequest(new { message = "Failed to create user" });
                }
            }
        }

        // ✅ Login or Resend OTP API
        [HttpPost("Login")]
        public IActionResult Login([FromBody] LoginRequest login)
        {
            var connString = _config.GetConnectionString("MyDBConnection");

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();

                // If password is empty, treat as "Resend OTP"
                if (string.IsNullOrEmpty(login.Password))
                {
                    // Check if user exists
                    string userExistsQuery = "SELECT COUNT(*) FROM Users WHERE NID = @NID";
                    using (SqlCommand userCmd = new SqlCommand(userExistsQuery, conn))
                    {
                        userCmd.Parameters.AddWithValue("@NID", login.NID);
                        int count = (int)userCmd.ExecuteScalar();
                        if (count == 0)
                        {
                            conn.Close();
                            return Ok(new { success = false, message = "User not found" });
                        }
                    }

                    GenerateAndStoreOtp(conn, login.NID);
                    conn.Close();
                    return Ok(new { success = true, message = "OTP resent" });
                }

                // Normal login flow
                string userCheckQuery = "SELECT COUNT(*) FROM Users WHERE NID = @NID AND Password = @Password";
                using (SqlCommand cmd = new SqlCommand(userCheckQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@NID", login.NID);
                    cmd.Parameters.AddWithValue("@Password", login.Password);

                    int userCount = (int)cmd.ExecuteScalar();

                    if (userCount > 0)
                    {
                        GenerateAndStoreOtp(conn, login.NID);
                        conn.Close();
                        return Ok(new { success = true, message = "OTP sent" });
                    }

                    conn.Close();
                    return Ok(new { success = false, message = "Invalid credentials" });
                }
            }
        }

        // ✅ Validate OTP API
        [HttpPost("ValidateOTP")]
        public IActionResult ValidateOTP([FromBody] OTPRequest request)
        {
            var connString = _config.GetConnectionString("MyDBConnection");

            using (SqlConnection conn = new SqlConnection(connString))
            {
                string otpQuery = @"
                    SELECT TOP 1 OTP, ExpiryTime
                    FROM OtpEntry
                    WHERE NID = @NID
                    ORDER BY ID DESC"; // Get latest OTP

                using (SqlCommand cmd = new SqlCommand(otpQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@NID", request.NID);
                    conn.Open();

                    SqlDataReader reader = cmd.ExecuteReader();
                    if (reader.Read())
                    {
                        string dbOtp = reader["OTP"].ToString();
                        DateTime expiryTime = Convert.ToDateTime(reader["ExpiryTime"]);
                        DateTime currentTime = DateTime.Now;

                        if (currentTime > expiryTime)
                        {
                            conn.Close();
                            return BadRequest(new { success = false, message = "OTP expired" });
                        }

                        if (dbOtp == request.OTP)
                        {
                            conn.Close();
                            return Ok(new { success = true, message = "OTP validated" });
                        }
                        else
                        {
                            conn.Close();
                            return BadRequest(new { success = false, message = "Invalid OTP" });
                        }
                    }
                    else
                    {
                        conn.Close();
                        return BadRequest(new { success = false, message = "No OTP found" });
                    }
                }
            }
        }

        // ✅ Shared method to generate/store OTP
        private void GenerateAndStoreOtp(SqlConnection conn, string nid)
        {
            var otp = new Random().Next(100000, 999999).ToString();
            var expiryTime = DateTime.Now.AddSeconds(30); // ⏱ 30s OTP validity

            string insertOtpQuery = "INSERT INTO OtpEntry (NID, OTP, ExpiryTime) VALUES (@NID, @OTP, @ExpiryTime)";
            using (SqlCommand insertCmd = new SqlCommand(insertOtpQuery, conn))
            {
                insertCmd.Parameters.AddWithValue("@NID", nid);
                insertCmd.Parameters.AddWithValue("@OTP", otp);
                insertCmd.Parameters.AddWithValue("@ExpiryTime", expiryTime);
                insertCmd.ExecuteNonQuery();
            }

            Console.WriteLine($"[Debug] OTP for {nid}: {otp}");
        }

        // ✅ Get platforms by NID
        [HttpGet("GetPlatformsByNID/{nid}")]
        public IActionResult GetPlatformsByNID(string nid)
        {
            var connString = _config.GetConnectionString("MyDBConnection");
            var platforms = new List<Platform>();

            using (SqlConnection conn = new SqlConnection(connString))
            {
                string query = "SELECT ID, Name, URL, NID FROM Platforms WHERE NID = @NID";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@NID", nid);

                    conn.Open();
                    SqlDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        platforms.Add(new Platform
                        {
                            Id = Convert.ToInt32(reader["ID"]),
                            Name = reader["Name"].ToString(),
                            URL = reader["URL"].ToString(),
                            NID = reader["NID"].ToString()
                        });
                    }
                    conn.Close();
                }
            }

            return Ok(platforms);
        }

        // ✅ Get username by NID
        [HttpGet("GetUserName/{nid}")]
        public IActionResult GetUserName(string nid)
        {
            var connString = _config.GetConnectionString("MyDBConnection");
            string name = null;

            using (SqlConnection conn = new SqlConnection(connString))
            {
                string query = "SELECT Name FROM Users WHERE NID = @NID";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@NID", nid);
                    conn.Open();
                    var result = cmd.ExecuteScalar();
                    conn.Close();

                    if (result != null)
                        name = result.ToString();
                }
            }

            if (name != null)
                return Ok(new { name });
            else
                return NotFound();
        }
    }

    // ✅ DTOs
    public class OTPRequest
    {
        public string NID { get; set; }
        public string OTP { get; set; }
    }

    public class LoginRequest
    {
        public string NID { get; set; }
        public string Password { get; set; }
    }
}
    