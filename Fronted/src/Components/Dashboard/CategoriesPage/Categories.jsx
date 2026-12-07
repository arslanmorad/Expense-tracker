import { useNavigate } from "react-router-dom";
import { API_ENDPOINTS } from "../../../Configration/Urls";
import { useEffect, useState } from "react";
import CreateCategoryPopup from "./CreateCategoryPopup";
import EditCategoryPopup from "./EditCategoryPopup";
import DeleteCategoryPopup from "./DeleteCategoryPopup";
import ViewCategoryTransactionsPopup from "./ViewCategoryTransactionsPopup";

export default function Categories() {
  const [incomeCategories, setIncomeCategories] = useState([]);
  const [expneseCategories, setExpenseCategories] = useState([]);
  const [isCreateCategoryOpen, setIsCreateCategoryOpen] = useState(false);
  const [isEditCategoryOpen, setIsEditCategoryOpen] = useState(false);
  const [isDeleteCategoryOpen, setIsDeleteCategoryOpen] = useState(false);
  const [isViewCategoryTransactions, setIsViewCategoryTransactions] = useState(false);
  const [allTransactions, setAllTransactions] = useState([]);
  const [selectedCategory, setSelectedCategory] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);

  const fetchAllIncomeCategories = async (e) => {
    const token = localStorage.getItem("token");
    if (!token) {
      setLoading(false);
      return;
    }

    setLoading(true);
    setError(null);

    try {
      const response = await fetch(API_ENDPOINTS.getAllIncomeCategories, {
        headers: {
          Authorization: "Bearer " + token,
        },
      });

      if (!response.ok) {
        setError("Failed to fetch all income categories");
        throw new Error("Failed to fetch all income categories");
      }

      const data = await response.json();

      const sortedCategories = data.sort(
        (a, b) => new Date(a.createdAt) - new Date(b.createdAt),
      );
      setIncomeCategories(sortedCategories);
    } catch (error) {
      setError(`Error fetching all income categories: ${error}`);
    } finally {
      setLoading(false);
    }
  };

   const fetchAllExpenseCategories = async (e) => {
    const token = localStorage.getItem("token");
    if (!token) {
      setLoading(false);
      return;
    }

    setLoading(true);
    setError(null);

    try {
      const response = await fetch(API_ENDPOINTS.getAllExpenseCategories, {
        headers: {
          Authorization: "Bearer " + token,
        },
      });

      if (!response.ok) {
        setError("Failed to fetch all expense categories");
        throw new Error("Failed to fetch all expense categories");
      }

      const data = await response.json();

      const sortedCategories = data.sort(
        (a, b) => new Date(a.createdAt) - new Date(b.createdAt),
      );

      setExpenseCategories(sortedCategories);

    } catch (error) {
      setError(`Error fetching all expense categories: ${error}`);
    } finally {
      setLoading(false);
    }
  };


  const fetchAllCategoryTransactions = async () => {
    const token = localStorage.getItem("token");
    if (!token) {
      setLoading(false);
      setError("User must be logged in");
      return;
    }

    setLoading(true);
    setError(null);

    try {
      var response = await fetch(API_ENDPOINTS.getAllTransactions, {
        headers: {
          Authorization: "Bearer " + token,
        },
      });

      if (!response.ok) {
        setError("Failed to get all the transactions");
        throw new Error("Failed get all the transactions");
      }

      const data = await response.json();
      const sortedTransactions = data.sort(
        (a, b) => new Date(b.createdAt) - new Date(a.createdAt),
      );
      setAllTransactions(sortedTransactions);
    } catch (error) {
      setError("Error geting all the transactions");
    } finally {
      setLoading(false);
    }
  };

  const loadPageData = async () => {
    setLoading(true);
    setError(null);

    await Promise.all(
      [fetchAllIncomeCategories(),
      fetchAllExpenseCategories(),
      fetchAllCategoryTransactions()]);

    setLoading(false);
  }

  useEffect(() => {
    loadPageData();
  }, []);

  const handleEditCategoryPopup = (category) => {
    setSelectedCategory(category);
    setIsEditCategoryOpen(true);
  };

  const handleDeleteCategoryPopup = (category) => {
    setSelectedCategory(category);
    setIsDeleteCategoryOpen(true);
  };

  const handleViewCategoryTransactionsPopup = (category) => {
    setSelectedCategory(category);
    setIsViewCategoryTransactions(true);
  };

  return (
    <div>
      <h2 className="budgets-title">Categories: </h2>

      <button
        className="create-budget"
        onClick={() => setIsCreateCategoryOpen(true)}
      >
        Create category
      </button>

      <div className="categories-columns">
          <div className="viewIncome-categories">
        <h3>Income Categories</h3>
        {loading ? (
          <p className="notMade">Loading...</p>
        ) : incomeCategories.length === 0 ? (
          <p className="notMade">No income categories yet</p>
        ) : (
          incomeCategories.map((category) => (
            <div className="categories-map" key={category.id}>
              <input
                type="text"
                value={`${category.name} ${category.icon} ${category.type}`}
                readOnly
              />
              <button
                className="view-transactions"
                onClick={() => handleViewCategoryTransactionsPopup(category)}
              >
                View transactions
              </button>
              <button
                className="edit-budget"
                onClick={() => handleEditCategoryPopup(category)}
              >
                Edit category
              </button>
              <button
                className="delete-budget"
                onClick={() => handleDeleteCategoryPopup(category)}
              >
                Delete category
              </button>
            </div>
          ))
        )}
      </div>

        <div className="viewExpense-categories">
        <h3>Expense Categories</h3>
        {loading ? (
          <p className="notMade">Loading...</p>
        ) : expneseCategories.length === 0 ? (
          <p className="notMade">No expense categories yet</p>
        ) : (
          expneseCategories.map((category) => (
            <div className="categories-map" key={category.id}>
              <input
                type="text"
                value={`${category.name} ${category.icon}`}
                readOnly
              />
              <button
                className="view-transactions"
                onClick={() => handleViewCategoryTransactionsPopup(category)}
              >
                View transactions
              </button>
              <button
                className="edit-budget"
                onClick={() => handleEditCategoryPopup(category)}
              >
                Edit category
              </button>
              <button
                className="delete-budget"
                onClick={() => handleDeleteCategoryPopup(category)}
              >
                Delete category
              </button>
            </div>
          ))
        )}
        </div>


     </div>
    
        {isCreateCategoryOpen && (
          <CreateCategoryPopup
            onClose={() => {
              setIsCreateCategoryOpen(false);
              fetchAllIncomeCategories();
              fetchAllExpenseCategories();
            }}
          />
        )}

        {isEditCategoryOpen && (
          <EditCategoryPopup
            category={selectedCategory}
            onClose={() => {
              setIsEditCategoryOpen(false);
              fetchAllIncomeCategories();
              fetchAllExpenseCategories();
            }}
          />
        )}

        {isDeleteCategoryOpen && (
          <DeleteCategoryPopup
            category={selectedCategory}
            onClose={() => {
              setIsDeleteCategoryOpen(false);
              fetchAllIncomeCategories();
              fetchAllExpenseCategories();
            }}
          />
        )}

        {isViewCategoryTransactions && (
          <ViewCategoryTransactionsPopup
            allTransactions={allTransactions}
            category={selectedCategory}
            onClose={() => {
              setIsViewCategoryTransactions(false);
              fetchAllIncomeCategories();
              fetchAllExpenseCategories();
            }}
          />
        )}
    </div>
  );
}