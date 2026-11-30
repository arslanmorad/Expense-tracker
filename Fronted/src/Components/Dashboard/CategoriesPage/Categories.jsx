import { useNavigate } from "react-router-dom";
import { API_ENDPOINTS } from "../../../Configration/Urls";
import { useEffect, useState } from "react";
import CreateCategoryPopup from "./CreateCategoryPopup";
import EditCategoryPopup from "./EditCategoryPopup";
import DeleteCategoryPopup from "./DeleteCategoryPopup";
import ViewCategoryTransactionsPopup from "./ViewCategoryTransactionsPopup";

export default function Categories() {
  const navigate = useNavigate();
  const [categories, setCategories] = useState([]);
  const [isCreateCategoryOpen, setIsCreateCategoryOpen] = useState(false);
  const [isEditCategoryOpen, setIsEditCategoryOpen] = useState(false);
  const [isDeleteCategoryOpen, setIsDeleteCategoryOpen] = useState(false);
  const [isViewCategoryTransactions, setIsViewCategoryTransactions] =
    useState(false);
  const [allTransactions, setAllTransactions] = useState([]);
  const [selectedCategory, setSelectedCategory] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);

  const fetchAllCategories = async (e) => {
    const token = localStorage.getItem("token");
    if (!token) {
      setLoading(false);
      return;
    }

    setLoading(true);
    setError(null);

    try {
      const response = await fetch(API_ENDPOINTS.getAllCategories, {
        headers: {
          Authorization: "Bearer " + token,
        },
      });

      if (!response.ok) {
        setError("Failed to fetch all categories");
        throw new Error("Failed to fetch all categories");
      }

      const data = await response.json();

      const sortedCategories = data.sort(
        (a, b) => new Date(a.createdAt) - new Date(b.createdAt),
      );
      setCategories(sortedCategories);
    } catch (error) {
      setError(`Error fetching all categories: ${error}`);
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
    await Promise.all([fetchAllCategories(), fetchAllCategoryTransactions()]);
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

      <div className="viewAcc-transactions">
        {loading ? (
          <p className="notMade">Loading...</p>
        ) : categories.length === 0 ? (
          <p className="notMade">No categories yet</p>
        ) : (
          categories.map((category) => (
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

        {isCreateCategoryOpen && (
          <CreateCategoryPopup
            onClose={() => {
              setIsCreateCategoryOpen(false);
              fetchAllCategories();
            }}
          />
        )}

        {isEditCategoryOpen && (
          <EditCategoryPopup
            category={selectedCategory}
            onClose={() => {
              setIsEditCategoryOpen(false);
              fetchAllCategories();
            }}
          />
        )}

        {isDeleteCategoryOpen && (
          <DeleteCategoryPopup
            category={selectedCategory}
            onClose={() => {
              setIsDeleteCategoryOpen(false);
              fetchAllCategories();
            }}
          />
        )}

        {isViewCategoryTransactions && (
          <ViewCategoryTransactionsPopup
            allTransactions={allTransactions}
            category={selectedCategory}
            onClose={() => {
              setIsViewCategoryTransactions(false);
              fetchAllCategories();
            }}
          />
        )}
      </div>
    </div>
  );
}
