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

        // ✅ 1. Sign Up API - Create User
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

        // ✅ 2. Login API - Verify User Credentials
        [HttpPost("Login")]
        public IActionResult Login([FromBody] LoginRequest login)
        {
            Console.WriteLine("Login Attempt: NID = " + login.NID + ", Password = " + login.Password);

            var connString = _config.GetConnectionString("MyDBConnection"); // ✅ ADD THIS LINE



            using (SqlConnection conn = new SqlConnection(connString))
            {
                string query = "SELECT COUNT(*) FROM Users WHERE NID = @NID AND Password = @Password";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@NID", login.NID);
                    cmd.Parameters.AddWithValue("@Password", login.Password);

                    conn.Open();
                    int userCount = (int)cmd.ExecuteScalar();
                    conn.Close();

                    if (userCount > 0)
                        return Ok(new { success = true });
                    else
                        return Ok(new { success = false });
                }
            }
        }

        // ✅ 3. Get Platforms for a specific NID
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

        // ✅ 4. NEW: Get User Name by NID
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
}



/*https://localhost:7292*/