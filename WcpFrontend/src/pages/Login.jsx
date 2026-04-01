import React, { useState } from "react";
import { useNavigate } from "react-router-dom";
import Cookies from "js-cookie";
import Swal from "sweetalert2";
import { useMqttStore } from "../store/useMqttStore"; 

const Login = () => {
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const navigate = useNavigate();
  
  const loginUser = useMqttStore((state) => state.loginUser);

  const handleLogin = async (e) => {
    e.preventDefault();

    if (!username || !password) {
      Swal.fire({
        icon: "warning",
        title: "Data belum lengkap",
        text: "NRP dan Kata Sandi harus diisi!",
      });
      return;
    }

    try {
      const response = await fetch("https://auth.tta-apps.com/api/auth/login", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ user_name: username, password: password }),
      });

      const data = await response.json();

      if (!response.ok) {
        throw new Error(
          response.status === 401 || response.status === 403
            ? "Username atau password salah."
            : data.message || "Terjadi kesalahan pada server."
        );
      }

      const user = data.result.user;
      
      if (!["DEHT", "DAHC"].includes(user.dept_code)) {
        Swal.fire({
          icon: "error",
          title: "Akses ditolak",
          text: "Akun ini tidak memiliki akses ke sistem.",
        });
        return;
      }

      Cookies.set("auth_token", data.result.token, { expires: 1, secure: true });
      Cookies.set("user", JSON.stringify(user), { expires: 1 });

      const userProfile = {
        nrp: user.nrp,
        nama: user.name,
        jabatan: user.pos_title,
        departemen: user.dept_desc
      };
      localStorage.setItem("user", JSON.stringify(userProfile));
      loginUser(userProfile);
      

      Swal.fire({
        icon: "success",
        title: "Login Berhasil",
        text: `Selamat datang, ${user.name}!`,
        timer: 1500,
        showConfirmButton: false,
      });

      setTimeout(() => navigate("/dashboard"), 1500);
      
    } catch (error) {
      const err = error instanceof Error ? error.message : "Login gagal";
      Swal.fire({ icon: "error", title: "Login Gagal", text: err });
    }
  };

  return (
    <div className="min-h-screen flex flex-col justify-center items-center bg-gray-100 px-4">
      <div className="flex gap-4 mb-6">
        <img src="/logo-top.png" alt="Logo TOP" className="h-12" />
        <img src="/logo-turangga.png" alt="Logo Turangga" className="h-12" />
      </div>
      
      <div className="w-full max-w-md bg-white rounded-xl shadow-lg p-8 border-t-4 border-blue-600">
        <h2 className="text-2xl font-bold text-center text-gray-800 mb-1">Login WCP 4</h2>
        <p className="text-center text-sm text-gray-500 mb-6 font-medium">Single Sign-On PT Telen Orbit Prima</p>

        <form onSubmit={handleLogin} className="space-y-5">
          <div>
            <label className="block text-sm font-bold text-gray-700 mb-1">NRP / User ID</label>
            <input 
              type="text" 
              value={username} 
              onChange={(e) => setUsername(e.target.value)} 
              className="w-full px-4 py-3 border border-gray-300 rounded-lg focus:ring-2 focus:ring-blue-500 focus:border-blue-500 transition-all outline-none font-medium"
              placeholder="Masukkan NRP Anda"
            />
          </div>
          <div>
            <label className="block text-sm font-bold text-gray-700 mb-1">Kata Sandi</label>
            <input 
              type="password" 
              value={password} 
              onChange={(e) => setPassword(e.target.value)} 
              className="w-full px-4 py-3 border border-gray-300 rounded-lg focus:ring-2 focus:ring-blue-500 focus:border-blue-500 transition-all outline-none"
              placeholder="••••••••"
            />
          </div>
          <button 
            type="submit" 
            className="w-full mt-4 font-bold py-3 px-4 rounded-lg shadow-md transition-all duration-200 text-sm uppercase tracking-wider bg-blue-600 hover:bg-blue-700 text-white hover:shadow-lg">
            MASUK
          </button>
        </form>
      </div>
    </div>
  );
};

export default Login;