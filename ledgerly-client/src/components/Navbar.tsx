import { NavLink, useNavigate } from 'react-router-dom';
import { useAppDispatch, useAppSelector } from '../app/hooks';
import { logout } from '../features/auth/authSlice';

export function Navbar() {
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const email = useAppSelector((state) => state.auth.email);

  function handleLogout() {
    dispatch(logout());
    navigate('/login');
  }

  return (
    <nav className="navbar">
      <div className="navbar-brand">Ledgerly</div>
      <div className="navbar-links">
        <NavLink to="/" end>
          Dashboard
        </NavLink>
        <NavLink to="/transactions">Transactions</NavLink>
        <NavLink to="/categories">Categories</NavLink>
      </div>
      <div className="navbar-user">
        <span>{email}</span>
        <button onClick={handleLogout}>Log out</button>
      </div>
    </nav>
  );
}
