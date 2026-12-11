import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { API_ENDPOINTS } from "../../Configration/Urls";

export default function Navbar({ currency, setCurrency, setCurrencySymbol }) {
  const navigate = useNavigate();
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState(null);

  const handleChangeCurrency = async (newCurrency, previousCurrency) => {
    const token = localStorage.getItem("token");
    if (!token || newCurrency === previousCurrency) {
      return;
    }

    setLoading(true);
    setError(null);

    const changeCurrency = {
      toCurrency: newCurrency,
      fromCurrency: previousCurrency,
    };

    try {
      const response = await fetch(API_ENDPOINTS.changeCurrency, {
        method: "PUT",
        headers: {
          "Content-Type": "application/json",
          Authorization: "Bearer " + token,
        },
        body: JSON.stringify(changeCurrency),
      });

      if (!response.ok) {
        const errorBody = await response.text();
        console.error("Backend error:", errorBody);
        setError(`Failed: ${response.status} — ${errorBody}`);
        return;
      }

      const data = await response.json();

      setCurrency(data.toCurrency);
      setCurrencySymbol(data.currencySymbol);
    } catch (error) {
      setError("Error changing currency: " + error.message);
    } finally {
      setLoading(false);
    }
  };

  function navigateHome() {
    navigate("/MainPage");
  }

  function navigateAccounts() {
    navigate("/Accounts");
  }

  function navigateCategories() {
    navigate("/Categories");
  }

  function navigateBudgets() {
    navigate("/Budgets");
  }

  function navigateTransactions() {
    navigate("/Transactions");
  }

  function navigateTransfers() {
    navigate("/Transfers");
  }

  function navigateAutoPayments() {
    navigate("/AutoPayments");
  }

  function navigateImportBankStatement() {
    navigate("/ImportBankStatement");
  }

  function navigateReports() {
    navigate("/Reports");
  }

  function navigateNofications() {
    navigate("/Nofications");
  }

  function navigateProfile() {
    navigate("/Profile");
  }

  function navigateLogout(e) {
    e.preventDefault();
    localStorage.removeItem("token");
    localStorage.removeItem("refreshToken");
    localStorage.removeItem("user");
    window.location.href = "/Login";
  }

  return (
    <header className="mainPage-header">
      <button className="header-btn" onClick={navigateHome}>
        Home
      </button>
      <button className="header-btn" onClick={navigateAccounts}>
        Accounts
      </button>
      <button className="header-btn" onClick={navigateCategories}>
        Categories
      </button>
      <button className="header-btn" onClick={navigateBudgets}>
        Budgets
      </button>
      <button className="header-transactions" onClick={navigateTransactions}>
        Transactions
      </button>
      <button className="header-btn" onClick={navigateTransfers}>
        Transfers
      </button>
      <button className="header-btn" onClick={navigateAutoPayments}>
        Auto payments
      </button>
      <button className="header-btn" onClick={navigateImportBankStatement}>
        Import bank statement
      </button>
      <button className="header-btn" onClick={navigateReports}>
        Reports
      </button>
      <button className="header-btn" onClick={navigateNofications}>
        Notifications
      </button>
      <button className="header-btn" onClick={navigateProfile}>
        Profile
      </button>
      <button className="header-btn" onClick={navigateLogout}>
        Logout
      </button>

      <div className="currency-selector">
        <label htmlFor="currency-select" className="currency-label">
          Currency
        </label>
        <select
          id="currency-select"
          className="currency-select"
          value={currency}
          disabled={loading}
          onChange={(c) => {
            handleChangeCurrency(c.target.value, currency);
          }}
        >
          <option value="USD">USD ($)</option>
          <option value="EUR">EUR (€)</option>
          <option value="GBP">GBP (£)</option>
          <option value="RUB">RUB (₽)</option>
          <option value="JOD">JOD (د.أ)</option>
          <option value="SAR">SAR (﷼)</option>
        </select>
      </div>
    </header>
  );
}
