import { useState } from 'react';
import './App.css';
import Intro from './Components/Intro';
import Login from './Components/Login';
import { Navigate, Outlet, Route, Routes } from 'react-router-dom';
import ForgetPassword from './Components/ForgetPassword';
import ResetPassword from './Components/ResetPassword';
import Signup from './Components/Signup';
import MainPage from './Components/Dashboard/MainPage';
import Accounts from './Components/Dashboard/AccountsPage/Accounts';
import Categories from './Components/Dashboard/CategoriesPage/Categories';
import Budgets from './Components/Dashboard/BudgetPage/Budgets';
import Transactions from './Components/Dashboard/TransactionsPage/Transactions';
import Transfers from './Components/Dashboard/TransfersPage/Transfers';
import AutoPayments from './Components/Dashboard/AutoPaymentsPage/AutoPayments';
import ImportBankStatement from './Components/Dashboard/ImportBankPage/ImportBankStatement';
import Nofications from './Components/Dashboard/NoficationsPage/Nofications';
import Profile from './Components/Dashboard/ProfilePage/Profile';
import ViewAccTransactions from './Components/Dashboard/AccountsPage/ViewAccTransactions';
import ViewAccTransfers from './Components/Dashboard/AccountsPage/ViewAccTransfers';
import Reports from './Components/Dashboard/ReportsPage/Reports';
import Navbar from './Components/Dashboard/Navbar';

function DashboardLayout({ currency, setCurrency, setCurrencySymbol }) {
  return (
    <>
      <Navbar
        currency={currency}
        setCurrency={setCurrency}
        setCurrencySymbol={setCurrencySymbol}
      />
      <Outlet />
    </>
  );
}

function App() {
  const [currency, setCurrency] = useState("USD");
  const [currencySymbol, setCurrencySymbol] = useState("$");

  const currencyProps = {
    currency,
    setCurrency,
    currencySymbol,
    setCurrencySymbol,
  };

  return (
    <Routes>
      <Route path="/Intro" element={<Intro />} />
      <Route path="/Login" element={<Login />} />
      <Route path="/Signup" element={<Signup />} />
      <Route path="/ForgetPassword" element={<ForgetPassword />} />
      <Route path="/ResetPassword" element={<ResetPassword />} />

      <Route
        element={
          <DashboardLayout
            currency={currency}
            setCurrency={setCurrency}
            setCurrencySymbol={setCurrencySymbol}
          />
        }
      >
        <Route path="/MainPage" element={<MainPage {...currencyProps} />} />
        <Route path="/Accounts" element={<Accounts {...currencyProps} />} />
        <Route path="/Categories" element={<Categories {...currencyProps} />} />
        <Route path="/Budgets" element={<Budgets {...currencyProps} />} />
        <Route path="/Transactions" element={<Transactions {...currencyProps} />} />
        <Route path="/Transfers" element={<Transfers {...currencyProps} />} />
        <Route path="/AutoPayments" element={<AutoPayments {...currencyProps} />} />
        <Route path="/ImportBankStatement" element={<ImportBankStatement {...currencyProps} />} />
        <Route path="/Reports" element={<Reports {...currencyProps} />} />
        <Route path="/Nofications" element={<Nofications {...currencyProps} />} />
        <Route path="/ViewAccTransactions" element={<ViewAccTransactions {...currencyProps} />} />
        <Route path="/ViewAccTransfers" element={<ViewAccTransfers {...currencyProps} />} />
        <Route path="/Profile" element={<Profile {...currencyProps} />} />
      </Route>

      <Route path="/" element={<Navigate to="/Intro" />} />
    </Routes>
  );
}

export default App;
