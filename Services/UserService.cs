using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using WebTechBMI.Data;
using WebTechBMI.Models;

namespace WebTechBMI.Services
{
    public class UserService
    {
        private readonly AppDbContext _context;

        public UserService(AppDbContext context)
        {
            _context = context;
        }

        public List<User> GetAllUsers()
        {
            return _context.Users.ToList();
        }

        public User? GetUserById(long id)
        {
            return _context.Users.FirstOrDefault(u => u.Id == id);
        }

        public List<User> SearchByName(string searchTerm)
        {
            return _context.Users
                .Where(u => u.Name.Contains(searchTerm))
                .ToList();
        }

        public bool AddUser(User user)
        {
            if (!ValidateUser(user))
                return false;

            _context.Users.Add(user);
            _context.SaveChanges();

            return true;
        }

        public bool UpdateUser(User user)
        {
            if (!ValidateUser(user))
                return false;

            var existingUser = _context.Users.FirstOrDefault(u => u.Id == user.Id);

            if (existingUser == null)
                return false;

            existingUser.Name = user.Name;
            existingUser.Age = user.Age;
            existingUser.Height = user.Height;
            existingUser.Weight = user.Weight;
            existingUser.Gender = user.Gender;
            existingUser.ActivityLevel = user.ActivityLevel;
            existingUser.Image = user.Image;

            _context.SaveChanges();

            return true;
        }

        public bool DeleteUser(long id)
        {
            var user = _context.Users.FirstOrDefault(u => u.Id == id);

            if (user == null)
                return false;

            _context.Users.Remove(user);
            _context.SaveChanges();

            return true;
        }

        private bool ValidateUser(User user)
        {
            if (string.IsNullOrWhiteSpace(user.Name))
                return false;

            if (user.Age <= 0)
                return false;

            if (user.Height <= 0)
                return false;

            if (user.Weight <= 0)
                return false;

            return true;
        }
    }
}