import { useEffect, useRef, useState } from "react";
import { API_ENDPOINTS } from "../../../Configration/Urls";
import "/src/Css/Dashboard/AutoPaymentsPage/AutoPaymentsButtons.css";

export default function CreateAutoPaymentPopup({ onClose }) {
  const dialogRef = useRef(null);
  const [amount, setAmount] = useState(0);
  const [type, setType] = useState("Expense");
  const [frequency, setFrequency] = useState("Daily");
  const [nextRunDate, setNextRunDate] = useState(
    new Date().toISOString().split("T")[0],
  );
  const [categoryId, setCategoryId] = useState(0);
  const [subCategoryId, setSubCategoryId] = useState(0);
  const [categories, setCategories] = useState([]);
  const [accountId, setAccountId] = useState(0);
  const [accounts, setAccounts] = useState([]);
  const [loading, setLoading] = useState(false);
  const [loadingCategory, setLoadingCategory] = useState(false);
  const [loadingAccount, setLoadingAccount] = useState(false);
  const [error, setError] = useState(null);

  useEffect(() => {
    dialogRef.current.showModal();
    fetchAllCategories();
    fetchAllAccounts();
  }, []);

  const filteredCategories = categories.filter((c) => c.type === type);
  const selectedCategory = filteredCategories.find((c) => c.id === categoryId);
  const availableSubCategories = selectedCategory?.subCategory || [];

  const handleCreateAutoPayment = async (e) => {
    e.preventDefault();

    const token = localStorage.getItem("token");
    if (!token) {
      setLoading(false);
      setError("User must be logged in");
      return;
    }

    setError(null);

    if (!accountId || !categoryId || amount <= 0 || !type || !frequency || !nextRunDate) {
      setError("Fill in the requirements");
      return;
    }

    const createAutoPayment = {
      AccountId: accountId,
      CategoryId: categoryId,
      SubCategoryId: subCategoryId > 0 ? subCategoryId : null,
      Amount: amount,
      Type: type,
      Frequency: frequency,
      NextRunDate: new Date(nextRunDate).toISOString(),
    };

    setLoading(true);

    try {
      const response = await fetch(API_ENDPOINTS.createRecurringRule, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          Authorization: "Bearer " + token,
        },
        body: JSON.stringify(createAutoPayment),
      });

      if (!response.ok) {
        const errorText = await response.text();
        setError(errorText || "Failed to create auto payment");
        throw new Error(errorText || "Failed to create auto payment");
      }

      await response.json();
      onClose();
    } catch (error) {
      setError(`Error creating auto payment: ${error.message}`);
    } finally {
      setLoading(false);
    }
  };

  const fetchAllCategories = async () => {
    const token = localStorage.getItem("token");
    if (!token) return;

    setLoadingCategory(true);
    setError(null);

    try {
      const [incomeRes, expenseRes] = await Promise.all([
        fetch(API_ENDPOINTS.getAllIncomeCategories, {
          headers: { Authorization: "Bearer " + token },
        }),
        fetch(API_ENDPOINTS.getAllExpenseCategories, {
          headers: { Authorization: "Bearer " + token },
        }),
      ]);

      if (!incomeRes.ok || !expenseRes.ok) {
        throw new Error("Failed to fetch all categories");
      }

      const [incomeData, expenseData] = await Promise.all([
        incomeRes.json(),
        expenseRes.json(),
      ]);

      setCategories([...incomeData, ...expenseData]);
    } catch (error) {
      setError(`Error fetching all categories: ${error.message}`);
    } finally {
      setLoadingCategory(false);
    }
  };

  const fetchAllAccounts = async () => {
    const token = localStorage.getItem("token");
    if (!token) return;

    setLoadingAccount(true);
    setError(null);

    try {
      const response = await fetch(API_ENDPOINTS.getAllAccounts, {
        headers: {
          Authorization: "Bearer " + token,
        },
      });

      if (!response.ok) {
        throw new Error("Failed to fetch all accounts");
      }

      const data = await response.json();
      setAccounts(data);
    } catch (error) {
      setError("Error fetching all accounts");
    } finally {
      setLoadingAccount(false);
    }
  };

  return (
    <dialog className="autoPayment-dialog" ref={dialogRef}>
      {error && <div className="autoPayment-error">{error}</div>}

      <button type="button" className="closeAutoPayment" onClick={() => onClose()}>
        ✕
      </button>
      <form onSubmit={handleCreateAutoPayment}>
        <label className="accountLabel">Account</label>
        <select
          value={accountId}
          onChange={(e) => setAccountId(parseInt(e.target.value) || 0)}
        >
          <option value={0}>
            {loadingAccount ? "Loading accounts..." : "Select an account"}
          </option>
          {accounts.map((account) => (
            <option value={account.id} key={account.id}>
              {`${account.name}`}
            </option>
          ))}
        </select>

        <div className="form-row">
          <div>
            <label className="freqeuncyLabel">Type</label>
            <select
              value={type}
              onChange={(e) => {
                setType(e.target.value);
                setCategoryId(0);
                setSubCategoryId(0);
              }}
            >
              <option value="Expense">Expense</option>
              <option value="Income">Income</option>
            </select>
          </div>

          <div>
            <label className="amountLabel">Amount</label>
            <input
              autoFocus
              className="amountInput"
              type="number"
              value={amount}
              onChange={(e) => setAmount(parseFloat(e.target.value) || 0)}
            />
          </div>
        </div>

        <div className="form-row">
          <div>
            <label className="freqeuncyLabel">Frequency</label>
            <select
              value={frequency}
              onChange={(e) => setFrequency(e.target.value)}
            >
              <option value="Daily">Daily</option>
              <option value="Weekly">Weekly</option>
              <option value="BiWeekly">Bi-Weekly</option>
              <option value="Monthly">Monthly</option>
              <option value="Quarterly">Quarterly</option>
              <option value="Yearly">Yearly</option>
            </select>
          </div>

          <div>
            <label className="nextRunDateLabel">Start Date</label>
            <input
              className="nextRunDateInput"
              type="date"
              value={nextRunDate}
              onChange={(e) => setNextRunDate(e.target.value)}
            />
          </div>
        </div>

        <label className="categoryLabel">Category</label>
        <select
          value={categoryId}
          onChange={(e) => {
            setCategoryId(parseInt(e.target.value) || 0);
            setSubCategoryId(0);
          }}
        >
          <option value={0}>
            {loadingCategory ? "Loading categories..." : "Select a category"}
          </option>
          {filteredCategories.map((category) => (
            <option value={category.id} key={category.id}>
              {`${category.name} ${category.icon}`}
            </option>
          ))}
        </select>

        {categoryId > 0 && availableSubCategories.length > 0 && (
          <div>
            <label className="categoryLabel">Sub-Category (Optional)</label>
            <select
              value={subCategoryId}
              onChange={(e) => setSubCategoryId(parseInt(e.target.value) || 0)}
            >
              <option value={0}>None (Parent category only)</option>
              {availableSubCategories.map((subCategory) => (
                <option value={subCategory.id} key={subCategory.id}>
                  {`${subCategory.name} ${subCategory.icon}`}
                </option>
              ))}
            </select>
          </div>
        )}

        <button className="transaction-create-button" type="submit">
          {loading ? "Creating..." : "Create"}
        </button>
      </form>

    </dialog>
  );
}
